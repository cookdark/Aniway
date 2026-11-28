using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(25)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInputReader), typeof(PlayerMovement))]
    public sealed class PlayerPartyController : MonoBehaviour
    {
        [SerializeField] private PlayerAnimalSlot[] _slots = new PlayerAnimalSlot[3];
        [Tooltip("이 몸에 붙은 동물 6마리의 칸 목록입니다. 동물 선택을 거쳐 오면 여기서 고른 순서대로 위의 3칸을 채웁니다.")]
        [SerializeField] private PlayerAnimalSlot[] _animalLibrary = new PlayerAnimalSlot[0];
        [SerializeField, Range(0, 2)] private int _initialSlot;
        [SerializeField] private PlayerSwapData _swapData;
        [SerializeField] private SpriteRenderer _bodyRenderer;
        [SerializeField] private PlayerSwapGroundRing _swapGroundRing;

        private static readonly int Moving = Animator.StringToHash("Moving");
        private readonly PlayerAnimalState[] _states = new PlayerAnimalState[3];
        private Animator _bodyAnimator;
        private AnimationClip[] _bodyClips;
        private string _bodyAction;
        private float _bodyActionEndsAt;
        private float _skillMotionStartedAt;
        private Vector3 _defaultBodyPosition;
        private static readonly Vector2[][] SkillOffsets =
        {
            new[] { new Vector2(0, 0), new Vector2(0, -1), new Vector2(0, 2), new Vector2(0, 4), new Vector2(0, 2), new Vector2(0, 0) },
            new[] { new Vector2(0, 0), new Vector2(0, -1), new Vector2(0, -2), new Vector2(0, -2), new Vector2(0, -1), new Vector2(0, 0) },
            new[] { new Vector2(0, 0), new Vector2(-1, -1), new Vector2(-2, -2), new Vector2(1, -2), new Vector2(1, -1), new Vector2(0, 0) },
            new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(-1, 2), new Vector2(-1, 2), new Vector2(0, 1), new Vector2(0, 0) },
            new[] { new Vector2(0, 0), new Vector2(0, -1), new Vector2(0, 0), new Vector2(-1, 1), new Vector2(0, 0), new Vector2(0, 0) },
            new[] { new Vector2(0, 0), new Vector2(0, -1), new Vector2(-1, -1), new Vector2(-2, 0), new Vector2(-1, 0), new Vector2(0, 0) }
        };
        private PlayerDash _dash;
        private Sprite _defaultBodySprite;
        private Vector3 _defaultBodyScale;
        private bool _defaultBodyFlip;
        private BoxCollider2D _bodyCollider;
        private Rect _defaultBodyCollision;
        private PlayerInputReader _input;
        private PlayerAim _aim;
        private PlayerMovement _movement;
        private PlayerAttackController _attacks;
        private PlayerSkillController _skills;
        private PlayerSwapAttack _swapAttack;
        private PlayerSwapEffect _swapEffect;
        private PlayerHealth _health;
        private PlayerSatiety _satiety;
        private bool _switching;
        private float _nextManualSwapTime;
        private float _swapPausedUntil;
        private int _lastSwapFrame = -1;

        public bool IsReady { get; private set; }
        public int CurrentSlotIndex { get; private set; } = -1;
        public PlayerAnimalState CurrentState => GetState(CurrentSlotIndex);
        public PlayerAnimalSlot CurrentSlot => CurrentSlotIndex >= 0 ? _slots[CurrentSlotIndex] : null;
        public bool IsGameOver { get; private set; }
        public bool SwappedThisFrame => _lastSwapFrame == Time.frameCount;
        public bool IsSwapPaused => Time.time < _swapPausedUntil;
        public float SwapPauseRemaining => Mathf.Max(0f, _swapPausedUntil - Time.time);
        public float ManualCooldownRemaining => Mathf.Max(0f, _nextManualSwapTime - Time.time);
        public SpriteRenderer BodyRenderer => _bodyRenderer;   // 연출(번쩍임·찌그러뜨림)이 몸 그림을 찾을 때 씁니다.
        public event Action<int, int, bool> Swapped;
        public event Action StateChanged;
        internal event Action<int, int> HpRestored;  // 회복한 슬롯과 회복 직전 HP
        public event Action GameOver;

        private void Awake()
        {
            _input = GetComponent<PlayerInputReader>();
            _aim = GetComponent<PlayerAim>();
            _movement = GetComponent<PlayerMovement>();
            _attacks = GetComponent<PlayerAttackController>();
            _skills = GetComponent<PlayerSkillController>();
            _swapAttack = GetComponent<PlayerSwapAttack>();
            _swapEffect = GetComponent<PlayerSwapEffect>();
            if (_swapEffect == null) _swapEffect = gameObject.AddComponent<PlayerSwapEffect>();
            _health = GetComponent<PlayerHealth>();
            _dash = GetComponent<PlayerDash>();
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
            _defaultBodyPosition = _bodyRenderer.transform.localPosition;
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
                int slot = i;
                _states[i].HpRestored += previousHp => HpRestored?.Invoke(slot, previousHp);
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

        internal bool ConfigureGalleryParty(string animalId, string donorId, out PlayerSkillBehaviour skill)
        {
            skill = null;
            if (!IsReady || !_input.GalleryControlled) return false;
            var actor = Array.Find(_animalLibrary, slot => slot?.Data?.AnimalId == animalId);
            var donor = Array.Find(_animalLibrary, slot => slot?.Data?.AnimalId == donorId);
            if (actor == null || donor?.Skill == null) return false;

            bool inherited = actor != donor;
            _slots = new[] { actor, inherited ? donor : null, null };
            _states[0] = new PlayerAnimalState(actor.Data);
            _states[1] = inherited ? new PlayerAnimalState(donor.Data) : null;
            _states[2] = null;
            _states[1]?.MarkRemoved(PlayerAnimalStatus.Consumed);
            CurrentSlotIndex = 0;
            ApplyCurrentAnimal();
            skill = donor.Skill;
            return true;
        }

        private void OnEnable()
        {
            if (_skills != null) _skills.SkillUsed += OnSkillUsed;
            if (_dash == null) return;
            _dash.DashStarted += OnDashStarted;
            _dash.DashEnded += OnDashEnded;
        }

        private void OnDisable()
        {
            if (_skills != null) _skills.SkillUsed -= OnSkillUsed;
            if (_dash != null)
            {
                _dash.DashStarted -= OnDashStarted;
                _dash.DashEnded -= OnDashEnded;
            }
            EndBodyAction();
        }

        private void Start()
        {
            if (!IsReady) return;
            if (CurrentSlotIndex < 0) EndParty();
            else
            {
                ApplyCurrentAnimal();
                if (TryGetComponent(out PlayerFarewellController farewell))
                    PlayerCrownDisplay.Attach(this, farewell);
            }
        }

        // 교대는 조준 갱신 후, 대시·스킬·기본 공격보다 먼저 처리합니다.
        private void LateUpdate()
        {
            if (!IsReady || IsGameOver) return;
            if (!SwappedThisFrame && _input.isActiveAndEnabled && _input.SwapSlotRequested >= 0)
                TryManualSwap(_input.SwapSlotRequested);
            if (_dash != null && _dash.IsDashing)
            {
                float horizontal = _dash.LastDashDirection.x;
                if (Mathf.Abs(horizontal) > 0.01f) _bodyRenderer.flipX = horizontal < 0f;
            }
            else if (_aim != null && _aim.HasAimTarget)
            {
                float horizontal = _aim.AimDirection.x;
                if (Mathf.Abs(horizontal) > 0.01f) _bodyRenderer.flipX = horizontal < 0f;
            }

            if (_bodyAnimator == null || _bodyAnimator.runtimeAnimatorController == null) return;
            if (_bodyAction != null)
            {
                if (_bodyAction == "Attack" || _bodyAction == "MoveAttack" ||
                    _bodyAction == "AttackFinisher" || _bodyAction == "MoveFinisherAttack")
                    UpdateAttackMotion();
                else if (_bodyAction.StartsWith("Skill", StringComparison.Ordinal))
                    UpdateSkillMotion();
                if (_bodyAction == "Dash" || Time.time < _bodyActionEndsAt) return;
                EndBodyAction();
            }

            _bodyAnimator.SetBool(Moving, _movement.Velocity.sqrMagnitude > 0.0001f);
        }

        internal void PlayAttackMotion(PlayerAttackBehaviour attack, float interval)
        {
            if (!isActiveAndEnabled || IsGameOver || SwappedThisFrame || CurrentSlot?.Attack != attack ||
                _bodyAction == "Dash" ||
                (_bodyAction != null && _bodyAction.StartsWith("Skill", StringComparison.Ordinal))) return;

            bool finisher = attack is RoadrunnerBasicAttack road && road.LastAttackIsFinisher;
            bool moving = _movement.Velocity.sqrMagnitude > 0.0001f;
            if (finisher && PlayBodyAction(moving ? "MoveFinisherAttack" : "AttackFinisher", interval)) return;
            if (moving && PlayBodyAction("MoveAttack", interval)) return;
            if (finisher && PlayBodyAction("AttackFinisher", interval)) return;
            PlayBodyAction("Attack", interval);
        }

        private void OnSkillUsed(PlayerSkillBehaviour skill)
        {
            if (!isActiveAndEnabled || IsGameOver || SwappedThisFrame ||
                _bodyAction == "Dash" || skill == null) return;

            // Inherited skills use the current animal's controller and the donor skill's motion.
            string state = skill.SkillId switch
            {
                "FoxFireLeap" => "SkillFoxLeap",
                "TurtleSelfProtection" => "SkillTurtleShield",
                "RhinoEarthCharge" => "SkillRhinoCharge",
                "RoadrunnerWindGather" => "SkillWindGather",
                "PlatypusDetectionPulse" => "SkillPlatypusPulse",
                "CobraVenomShot" => "SkillCobraShot",
                _ => null
            };
            float duration = skill switch
            {
                FoxLeapSkill leap => Mathf.Max(0.01f, leap.LastLeapDuration),
                RhinoChargeSkill charge when charge.Data != null =>
                    charge.Data.PreparationDuration + charge.Data.Distance / Mathf.Max(0.01f, charge.Data.Speed),
                CobraShotSkill shot when shot.Data != null => shot.Data.PreparationDuration + 0.15f,
                _ => 0.5f
            };
            if (state != null) PlayBodyAction(state, duration, fitDuration: true);
        }

        private void OnDashStarted()
        {
            float horizontal = _dash.LastDashDirection.x;
            if (Mathf.Abs(horizontal) > 0.01f) _bodyRenderer.flipX = horizontal < 0f;
            PlayBodyAction("Dash", Mathf.Max(0.01f, _movement.RemainingMotionTime), fitDuration: true);
        }

        private void OnDashEnded()
        {
            if (_bodyAction == "Dash") EndBodyAction();
        }

        private void UpdateSkillMotion()
        {
            int type = _bodyAction switch
            {
                "SkillFoxLeap" => 0,
                "SkillTurtleShield" => 1,
                "SkillRhinoCharge" => 2,
                "SkillWindGather" => 3,
                "SkillPlatypusPulse" => 4,
                "SkillCobraShot" => 5,
                _ => -1
            };
            if (type < 0) return;
            float duration = Mathf.Max(0.01f, _bodyActionEndsAt - _skillMotionStartedAt);
            int frame = Mathf.Clamp(Mathf.FloorToInt((Time.time - _skillMotionStartedAt) / duration * 6f), 0, 5);
            Vector2 offset = SkillOffsets[type][frame];
            float facing = _bodyRenderer.flipX ? -1f : 1f;
            _bodyRenderer.transform.localPosition = _defaultBodyPosition + new Vector3(offset.x * facing, offset.y, 0f) / 48f;
        }

        private void UpdateAttackMotion()
        {
            bool moving = _movement.Velocity.sqrMagnitude > 0.0001f;
            bool wasMoving = _bodyAction == "MoveAttack" || _bodyAction == "MoveFinisherAttack";
            if (moving == wasMoving || Time.time >= _bodyActionEndsAt) return;

            bool finisher = _bodyAction == "AttackFinisher" || _bodyAction == "MoveFinisherAttack";
            string next = finisher
                ? (moving ? "MoveFinisherAttack" : "AttackFinisher")
                : (moving ? "MoveAttack" : "Attack");
            int stateHash = Animator.StringToHash("Base Layer." + next);
            if (!_bodyAnimator.HasState(0, stateHash)) return;

            string suffix = "_" + next;
            foreach (AnimationClip clip in _bodyClips)
            {
                if (!clip.name.EndsWith(suffix, StringComparison.Ordinal) || clip.length <= 0f) continue;
                float phase = Mathf.Clamp01(_bodyAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime);
                float remaining = Mathf.Max(0.01f, _bodyActionEndsAt - Time.time);
                _bodyAction = next;
                _bodyAnimator.Play(stateHash, 0, phase);
                _bodyAnimator.speed = Mathf.Max(0.01f, clip.length * (1f - phase) / remaining);
                return;
            }
        }

        private bool PlayBodyAction(string state, float duration, bool fitDuration = false)
        {
            if (_bodyClips == null || _bodyAnimator == null || !_bodyAnimator.isActiveAndEnabled) return false;
            int stateHash = Animator.StringToHash("Base Layer." + state);
            if (!_bodyAnimator.HasState(0, stateHash)) return false;

            string suffix = "_" + state;
            foreach (AnimationClip clip in _bodyClips)
            {
                if (!clip.name.EndsWith(suffix, StringComparison.Ordinal) || clip.length <= 0f) continue;
                float playDuration = fitDuration ? duration : Mathf.Min(duration, clip.length);
                playDuration = Mathf.Max(0.01f, playDuration);
                if (_bodyAction != null && _bodyAction.StartsWith("Skill", StringComparison.Ordinal))
                    _bodyRenderer.transform.localPosition = _defaultBodyPosition;
                _bodyAction = state;
                _bodyActionEndsAt = Time.time + playDuration;
                if (state.StartsWith("Skill", StringComparison.Ordinal)) _skillMotionStartedAt = Time.time;
                _bodyAnimator.speed = clip.length / playDuration;
                _bodyAnimator.Play(stateHash, 0, 0f);
                return true;
            }
            return false;
        }

        private void EndBodyAction()
        {
            if (_bodyAction == null) return;
            if (_bodyAction.StartsWith("Skill", StringComparison.Ordinal))
                _bodyRenderer.transform.localPosition = _defaultBodyPosition;
            _bodyAction = null;
            if (_bodyAnimator == null) return;

            _bodyAnimator.speed = 1f;
            if (!_bodyAnimator.isActiveAndEnabled || _bodyAnimator.runtimeAnimatorController == null) return;
            bool moving = !IsGameOver && _movement.Velocity.sqrMagnitude > 0.0001f;
            _bodyAnimator.SetBool(Moving, moving);
            int state = Animator.StringToHash(moving ? "Base Layer.Walk" : "Base Layer.Idle");
            if (_bodyAnimator.HasState(0, state)) _bodyAnimator.Play(state, 0, 0f);
            else _bodyAnimator.Play(Animator.StringToHash("Base Layer.Idle"), 0, 0f);
        }

        public PlayerAnimalState GetState(int index) => index >= 0 && index < 3 ? _states[index] : null;
        public PlayerAnimalSlot GetSlot(int index) => index >= 0 && index < 3 ? _slots[index] : null;
        public bool IsPlayable(int index) => GetState(index) != null && GetState(index).IsPlayable;

        internal SpriteRenderer CreateFarewellBody(PlayerAnimalData animal, Transform parent, Vector2 position)
        {
            var body = new GameObject(animal.AnimalId);
            body.layer = _bodyRenderer.gameObject.layer;
            Transform source = _bodyRenderer.transform;
            body.transform.SetParent(parent);
            Vector3 bodyPosition = source.parent != null
                ? source.parent.TransformPoint(_defaultBodyPosition) : _defaultBodyPosition;
            body.transform.SetPositionAndRotation(
                bodyPosition + (Vector3)(position - (Vector2)transform.position), source.rotation);
            Vector3 parentScale = source.parent != null ? source.parent.lossyScale : Vector3.one;
            body.transform.localScale = Vector3.Scale(parentScale, GetBodyScale(animal));

            var renderer = body.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = _bodyRenderer.sharedMaterial;
            renderer.sortingLayerID = _bodyRenderer.sortingLayerID;
            renderer.sortingOrder = _bodyRenderer.sortingOrder;
            renderer.sprite = _defaultBodySprite;
            renderer.color = animal.BodyTint;
            renderer.flipX = _defaultBodyFlip;
            if (animal.BodyAnimation != null)
            {
                var animator = body.AddComponent<Animator>();
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.runtimeAnimatorController = animal.BodyAnimation;
                animator.Update(0f);
            }
            return renderer;
        }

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
            _swapEffect.Capture(_bodyRenderer);
            _switching = true;
            int previous = CurrentSlotIndex;
            _movement.CancelCurrentMotion();
            CurrentSlotIndex = index;
            _lastSwapFrame = Time.frameCount;
            _nextManualSwapTime = Time.time + Mathf.Max(0f, _swapData.ManualCooldown);
            _swapPausedUntil = Time.time + Mathf.Max(0f, _swapData.PauseDuration);
            _input.ClearBlockedInput();
            ApplyCurrentAnimal();
            if (_swapAttack != null) _swapAttack.Perform(CurrentState.Data);
            _swapEffect.Play(_bodyRenderer, _swapGroundRing, grantProtection: automatic);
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
            EndBodyAction();
            _bodyRenderer.color = animal.BodyTint;
            RuntimeAnimatorController controller = animal.BodyAnimation;
            _bodyClips = controller != null ? controller.animationClips : null;
            if (controller != null && _bodyAnimator == null)
                _bodyAnimator = _bodyRenderer.gameObject.AddComponent<Animator>();

            if (_bodyAnimator != null && _bodyAnimator.runtimeAnimatorController != controller)
            {
                _bodyAnimator.runtimeAnimatorController = controller;
                if (controller != null && _bodyAnimator.isActiveAndEnabled) _bodyAnimator.Update(0f);
            }
            // 48px짜리 그림을 1m 크기로 표시하고, 기존 시험용 그림은 원래 배율을 씁니다.
            _bodyRenderer.transform.localScale = GetBodyScale(animal);
            if (controller == null)
            {
                _bodyRenderer.sprite = _defaultBodySprite;
                _bodyRenderer.flipX = _defaultBodyFlip;
            }
        }

        private Vector3 GetBodyScale(PlayerAnimalData animal) =>
            animal.BodyAnimation != null ? Vector3.one : _defaultBodyScale;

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
