using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(25)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerMovement), typeof(PlayerInvulnerability))]
    public sealed class PlayerPartyController : MonoBehaviour
    {
        [SerializeField] private PlayerAnimalSlot[] _slots = new PlayerAnimalSlot[3];
        [Tooltip("이 몸에 붙은 동물 6마리의 칸 목록입니다. 동물 선택을 거쳐 오면 여기서 고른 순서대로 위의 3칸을 채웁니다.")]
        [SerializeField] private PlayerAnimalSlot[] _animalLibrary = new PlayerAnimalSlot[0];
        [SerializeField, Range(0, 2)] private int _initialSlot;
        [SerializeField] private PlayerSwapData _swapData;
        [SerializeField] private SpriteRenderer _bodyRenderer;

        private static readonly int Moving = Animator.StringToHash("Moving");
        private readonly PlayerAnimalState[] _states = new PlayerAnimalState[3];
        private Animator _bodyAnimator;
        private Sprite _defaultBodySprite;
        private Vector3 _defaultBodyScale;
        private bool _defaultBodyFlip;
        private BoxCollider2D _bodyCollider;
        private Rect _defaultBodyCollision;
        private PlayerInputReader _input;
        private PlayerMovement _movement;
        private PlayerInvulnerability _protection;
        private PlayerAttackController _attacks;
        private PlayerSkillController _skills;
        private PlayerSwapAttack _swapAttack;
        private PlayerHealth _health;
        private PlayerSatiety _satiety;
        private bool _switching;
        private float _nextManualSwapTime;
        private float _skillLockedUntil;
        private int _lastSwapFrame = -1;

        public bool IsReady { get; private set; }
        public int CurrentSlotIndex { get; private set; } = -1;
        public PlayerAnimalState CurrentState => GetState(CurrentSlotIndex);
        public PlayerAnimalSlot CurrentSlot => CurrentSlotIndex >= 0 ? _slots[CurrentSlotIndex] : null;
        public bool IsGameOver { get; private set; }
        public bool SwappedThisFrame => _lastSwapFrame == Time.frameCount;
        public bool IsSkillLocked => Time.time < _skillLockedUntil;
        public float SkillLockRemaining => Mathf.Max(0f, _skillLockedUntil - Time.time);
        public float ManualCooldownRemaining => Mathf.Max(0f, _nextManualSwapTime - Time.time);
        public SpriteRenderer BodyRenderer => _bodyRenderer;   // 연출(번쩍임·찌그러뜨림)이 몸 그림을 찾을 때 씁니다.
        public event Action<int, int, bool> Swapped;
        public event Action StateChanged;
        public event Action GameOver;

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _movement = GetComponent<PlayerMovement>();
            _protection = GetComponent<PlayerInvulnerability>();
            _attacks = GetComponent<PlayerAttackController>();
            _skills = GetComponent<PlayerSkillController>();
            _swapAttack = GetComponent<PlayerSwapAttack>();
            _health = GetComponent<PlayerHealth>();
            _satiety = GetComponent<PlayerSatiety>();
            _bodyCollider = GetComponent<BoxCollider2D>();
            if (_bodyCollider != null)
                _defaultBodyCollision = new Rect(_bodyCollider.offset - _bodyCollider.size * 0.5f, _bodyCollider.size);
            if (_slots.Length != 3 || _swapData == null || _bodyRenderer == null)
            {
                Debug.LogError("PlayerPartyController: 슬롯 3칸·교대 데이터·몸체 그림을 연결해 주세요.", this);
                enabled = false;
                return;
            }
            if (RunSetup.HasSelection) UseRunParty();
            _defaultBodySprite = _bodyRenderer.sprite;
            _defaultBodyScale = _bodyRenderer.transform.localScale;
            _defaultBodyFlip = _bodyRenderer.flipX;
            var ids = new HashSet<string>();
            for (int i = 0; i < _slots.Length; i++)
            {
                PlayerAnimalData data = _slots[i] != null ? _slots[i].Data : null;
                if (data == null) continue;
                if (string.IsNullOrEmpty(data.AnimalId) || !ids.Add(data.AnimalId) ||
                    data.HealthData == null || data.SatietyData == null ||
                    (_slots[i].Attack != null && _slots[i].Attack.gameObject != gameObject) ||
                    (_slots[i].Skill != null && _slots[i].Skill.gameObject != gameObject))
                {
                    Debug.LogError("PlayerPartyController: 중복 동물·누락된 기본 데이터·다른 몸체의 능력을 확인해 주세요.", this);
                    enabled = false;
                    return;
                }
                _states[i] = new PlayerAnimalState(data);
            }
            CurrentSlotIndex = IsPlayable(_initialSlot) ? _initialSlot : FindNextPlayable(-1);
            IsReady = true;
        }

        // 동물 선택을 거쳐 왔으면 고른 순서대로 칸을 채웁니다. 칸 번호가 곧 번호키 1·2·3입니다(SFR-001).
        // 목록에 없는 동물이 있으면 오류를 남기고 Inspector의 3칸을 그대로 씁니다.
        private void UseRunParty()
        {
            var slots = new PlayerAnimalSlot[RunSetup.PartySize];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = FindInLibrary(RunSetup.Party[i]);
                if (slots[i] != null) continue;
                Debug.LogError($"PlayerPartyController: 칸 목록에 {RunSetup.Party[i].DisplayName}이(가) 없어 Inspector 파티를 씁니다.", this);
                return;
            }
            _slots = slots;
        }

        private PlayerAnimalSlot FindInLibrary(PlayerAnimalData data)
        {
            foreach (PlayerAnimalSlot slot in _animalLibrary)
                if (slot != null && slot.Data == data) return slot;
            return null;
        }

        private void Start()
        {
            if (!IsReady) return;
            if (CurrentSlotIndex < 0) EndParty();
            else ApplyCurrentAnimal();
        }

        // 교대는 조준 갱신 후, 대시·스킬·기본 공격보다 먼저 처리합니다.
        private void LateUpdate()
        {
            if (!IsReady || IsGameOver) return;
            if (!SwappedThisFrame && _input.isActiveAndEnabled && _input.SwapSlotRequested >= 0)
                TryManualSwap(_input.SwapSlotRequested);
            if (_bodyAnimator == null || _bodyAnimator.runtimeAnimatorController == null) return;

            Vector2 velocity = _movement.Velocity;
            _bodyAnimator.SetBool(Moving, velocity.sqrMagnitude > 0.0001f);
            if (Mathf.Abs(velocity.x) > 0.01f) _bodyRenderer.flipX = velocity.x < 0f;
        }

        public PlayerAnimalState GetState(int index) => index >= 0 && index < 3 ? _states[index] : null;
        public PlayerAnimalSlot GetSlot(int index) => index >= 0 && index < 3 ? _slots[index] : null;
        public bool IsPlayable(int index) => GetState(index) != null && GetState(index).IsPlayable;

        public int SurvivingCount
        {
            get
            {
                int count = 0;
                foreach (PlayerAnimalState state in _states)
                    if (state != null && state.IsPlayable) count++;
                return count;
            }
        }

        public bool TryFeedSurvivingAnimals(float amount)
        {
            if (!IsReady || IsGameOver || amount <= 0f) return false;
            bool fed = false;
            foreach (PlayerAnimalState state in _states)
            {
                if (state == null || !state.IsPlayable || state.Satiety >= state.MaximumSatiety) continue;
                state.RestoreSatiety(amount);
                fed = true;
            }
            if (!fed) return false;
            if (_satiety != null) _satiety.NotifyAnimalChanged();
            StateChanged?.Invoke();
            return true;
        }

        public void HealSurvivingAnimals(int amount)
        {
            if (!IsReady || IsGameOver || amount <= 0) return;
            foreach (PlayerAnimalState state in _states)
                state?.RestoreHp(amount);
            if (_health != null) _health.NotifyAnimalChanged();
            StateChanged?.Invoke();
        }

        // 버프의 최대 HP 배율을 세 동물 모두에 적용합니다(파티 효과).
        public void SetMaxHpMultiplier(float multiplier)
        {
            if (!IsReady) return;
            foreach (PlayerAnimalState state in _states)
                state?.SetMaxHpMultiplier(multiplier);
            if (_health != null) _health.NotifyAnimalChanged();
            StateChanged?.Invoke();
        }

        public bool TryManualSwap(int index)
        {
            if (!isActiveAndEnabled || !IsReady || IsGameOver || _switching || SwappedThisFrame ||
                !_input.isActiveAndEnabled || _input.GameplayBlocked || CurrentState == null || !CurrentState.IsPlayable ||
                index == CurrentSlotIndex || !IsPlayable(index) || ManualCooldownRemaining > 0f) return false;
            return SwapTo(index, false);
        }

        public void HandleDefeat()
        {
            if (!IsReady || IsGameOver || _switching || (CurrentState != null && CurrentState.IsPlayable)) return;
            int next = FindNextPlayable(CurrentSlotIndex);
            if (next < 0) EndParty();
            else SwapTo(next, true);
        }

        private int FindNextPlayable(int after)
        {
            for (int offset = 1; offset <= 3; offset++)
            {
                int index = (after + offset + 3) % 3;
                if (IsPlayable(index)) return index;
            }
            return -1;
        }

        private bool SwapTo(int index, bool automatic)
        {
            if (!IsPlayable(index) || index == CurrentSlotIndex) return false;
            _switching = true;
            int previous = CurrentSlotIndex;
            _movement.CancelCurrentMotion();
            CurrentSlotIndex = index;
            _lastSwapFrame = Time.frameCount;
            _nextManualSwapTime = Time.time + Mathf.Max(0f, _swapData.ManualCooldown);
            _skillLockedUntil = Time.time + Mathf.Max(0f, _swapData.SkillLockDuration);
            _protection.GrantProtection(automatic ? _swapData.AutomaticInvulnerability : _swapData.ManualInvulnerability);
            ApplyCurrentAnimal();
            if (_swapAttack != null) _swapAttack.Perform(CurrentState.Data);
            _switching = false;
            Swapped?.Invoke(previous, index, automatic);
            StateChanged?.Invoke();
            return true;
        }

        private void ApplyCurrentAnimal()
        {
            PlayerAnimalSlot selected = CurrentSlot;
            // 몸에 붙은 모든 공격 중 지금 동물의 것만 켭니다. 파티 밖 동물의 공격은 늘 꺼져 있습니다.
            foreach (PlayerAttackBehaviour attack in GetComponents<PlayerAttackBehaviour>())
                attack.enabled = attack == selected.Attack;
            // 스킬은 스킬 컨트롤러가 몸의 모든 스킬을 끄고 쓸 것만 켭니다. 컨트롤러가 없을 때만 여기서 정리합니다.
            if (_skills == null)
                foreach (PlayerSkillBehaviour skill in GetComponents<PlayerSkillBehaviour>())
                    skill.enabled = skill == selected.Skill;
            if (_attacks != null) _attacks.SelectAttack(selected.Attack);
            if (_skills != null) _skills.ResetForAnimal(selected.Skill);
            ApplyBodyAnimation(CurrentState.Data);
            if (_bodyCollider != null)
            {
                Rect collision = CurrentState.Data.BodyCollision;
                if (collision.width <= 0f || collision.height <= 0f) collision = _defaultBodyCollision;
                _bodyCollider.size = collision.size;
                _bodyCollider.offset = collision.center;
            }
            var attackPreview = GetComponent<PlayerAttackPreview>();
            if (attackPreview != null) attackPreview.Hide();
            var leapPreview = GetComponent<FoxLeapPreview>();
            if (leapPreview != null) leapPreview.Clear();
            if (_health != null) _health.NotifyAnimalChanged();
            if (_satiety != null) _satiety.NotifyAnimalChanged();
        }

        private void ApplyBodyAnimation(PlayerAnimalData animal)
        {
            _bodyRenderer.color = animal.BodyTint;
            RuntimeAnimatorController controller = animal.BodyAnimation;
            if (controller != null && _bodyAnimator == null)
                _bodyAnimator = _bodyRenderer.gameObject.AddComponent<Animator>();

            if (_bodyAnimator != null && _bodyAnimator.runtimeAnimatorController != controller)
            {
                _bodyAnimator.runtimeAnimatorController = controller;
                if (controller != null && _bodyAnimator.isActiveAndEnabled) _bodyAnimator.Update(0f);
            }
            // 48px짜리 그림을 1m 크기로 표시하고, 기존 시험용 그림은 원래 배율을 씁니다.
            _bodyRenderer.transform.localScale = controller != null ? Vector3.one : _defaultBodyScale;
            if (controller == null)
            {
                _bodyRenderer.sprite = _defaultBodySprite;
                _bodyRenderer.flipX = _defaultBodyFlip;
            }
        }

        internal bool TryRecoverAfterStage()
        {
            if (!IsReady || IsGameOver) return false;
            _movement.CancelCurrentMotion();
            foreach (PlayerAnimalState state in _states)
                state?.RecoverAfterStage();
            if (_health != null) _health.NotifyAnimalChanged();
            StateChanged?.Invoke();
            return true;
        }

        internal bool TryReturnAnimal(int index) => TryDepartAnimal(index, PlayerAnimalStatus.Returned);
        internal bool TryConsumeAnimal(int index) => TryDepartAnimal(index, PlayerAnimalStatus.Consumed);

        private bool TryDepartAnimal(int index, PlayerAnimalStatus method)
        {
            if (!IsReady || IsGameOver || _switching || !IsPlayable(index) || SurvivingCount <= 1) return false;
            _switching = true;
            int previous = CurrentSlotIndex;
            _movement.CancelCurrentMotion();
            _states[index].MarkRemoved(method);
            // 포식 보상은 떠난 동물의 자원이 아닌 남은 동물들의 포만감을 채웁니다.
            if (method == PlayerAnimalStatus.Consumed)
                foreach (PlayerAnimalState state in _states)
                    if (state != null && state.IsPlayable) state.RestoreSatiety(state.MaximumSatiety);
            if (CurrentSlotIndex == index)
            {
                CurrentSlotIndex = FindNextPlayable(index);
                _lastSwapFrame = Time.frameCount;
            }
            ApplyCurrentAnimal();
            _switching = false;
            if (previous != CurrentSlotIndex) Swapped?.Invoke(previous, CurrentSlotIndex, false);
            StateChanged?.Invoke();
            return true;
        }

        // 기존 연결점입니다. 작별 보상은 전용 컨트롤러가 처리합니다.
        public bool TryRemoveInactiveAnimal(int index, PlayerAnimalStatus status)
        {
            PlayerAnimalState state = GetState(index);
            if (!IsReady || IsGameOver || index == CurrentSlotIndex || state == null || !state.MarkRemoved(status)) return false;
            StateChanged?.Invoke();
            return true;
        }

        private void EndParty()
        {
            if (IsGameOver) return;
            IsGameOver = true;
            _movement.CancelCurrentMotion();
            _input.enabled = false;
            _movement.enabled = false;
            if (_bodyAnimator != null && _bodyAnimator.runtimeAnimatorController != null)
                _bodyAnimator.SetBool(Moving, false);
            var body = GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
                body.constraints = RigidbodyConstraints2D.FreezeAll;
            }
            StateChanged?.Invoke();
            GameOver?.Invoke();
        }
    }
}
