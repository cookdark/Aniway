using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>HUD 아래쪽: 파티 칸 3개(조작 중 칸은 크게, 나머지는 옆으로 밀림) · 축복 판 · 음식 판 · 버프 아이콘 줄 · 상태 한 줄(습성 충전·무적),
    /// 오른쪽 아래 습성 칸 2개(귀향으로 얻은 습성) · 대시 원 · 큰 스킬 원(테두리 = 지금 동물 속성) · 보조 스킬 원 2개(앞 = Q로 다음에 고를 스킬, 뒤 = 그다음, 흐리게).
    /// 매 프레임 끝에 플레이어 부품들을 읽어 그린다(읽기만 하고 게임은 바꾸지 않는다).</summary>
    [DefaultExecutionOrder(220)]
    public sealed class StageHudParty : MonoBehaviour
    {
        [SerializeField] private GameObject _player;
        [SerializeField] private HudSkin _skin;
        [Tooltip("동물 그림을 찾을 카드 데이터(Card_*)")]
        [SerializeField] private AnimalCardData[] _animals = new AnimalCardData[0];
        [Header("파티 칸 줄")]
        [SerializeField] private HudPartySlotView[] _slots = new HudPartySlotView[0];
        [SerializeField] private RectTransform _blessingPlate;
        [Tooltip("칸 줄 왼쪽 아래 모서리의 자리(화면 왼쪽 아래 기준)")]
        [SerializeField] private Vector2 _rowCorner = new Vector2(16f, 36.8f);
        [SerializeField] private float _slotGap = 15f;
        [Header("음식·축복·버프·상태")]
        [SerializeField] private TMP_Text _food, _status;
        [Tooltip("상태 한 줄 앞의 지금 동물 습성 아이콘(습성이라는 표시)")]
        [SerializeField] private Image _statusIcon;
        [SerializeField] private Image[] _blessingDots = new Image[0];
        [SerializeField] private float _blessingDotSpacing = 20.8f;
        [Tooltip("버프 아이콘(아래부터 위로). 각 아이콘의 부모가 칸 틀이라, 틀째 켜고 끈다")]
        [SerializeField] private Image[] _buffIcons = new Image[0];
        [Header("오른쪽 아래 — 습성 칸·대시·스킬")]
        [Tooltip("귀향으로 얻은 습성 아이콘(귀향한 순서대로, 최대 2). 각 아이콘의 부모가 빈 칸 그림")]
        [SerializeField] private Image[] _habitIcons = new Image[0];
        [SerializeField] private HudSkillSlotView _dashSlot, _mainSkill;
        [Tooltip("보조 스킬 원: 0 = 앞(Q로 다음에 고를 스킬), 1 = 뒤(그다음, 흐리게). 포식할 때마다 하나씩 보인다")]
        [SerializeField] private HudSkillSlotView[] _nextSkills = new HudSkillSlotView[0];
        [Tooltip("큰 스킬 원 테두리(속성 색으로 살짝 물들임)와 그 위 속성 배지의 아이콘")]
        [SerializeField] private Image _skillRing, _skillElement;
        [SerializeField] private ElementPalette _palette;
        [Tooltip("테두리를 속성 색으로 물들이는 정도(0 = 그림 그대로)")]
        [SerializeField, Range(0f, 1f)] private float _ringTint = 0.35f;
        // 카메라 여유·반투명이 읽는 아래쪽 칸: 파티 칸 / 스킬 칸(큰 원·대시·습성) / 다음 스킬 원(반투명만, 카메라 여유에는 안 넣음)
        internal RectTransform[] PartyRects => System.Array.ConvertAll(_slots, slot => slot.Rect);
        internal RectTransform[] SkillRects => System.Array.ConvertAll(new Component[] { _mainSkill, _dashSlot }, c => (RectTransform)c.transform);
        internal RectTransform[] NextSkillRects => System.Array.ConvertAll(_nextSkills, c => (RectTransform)c.transform);
        internal RectTransform[] HabitRects => System.Array.ConvertAll(_habitIcons, icon => (RectTransform)icon.transform.parent);

        private PlayerPartyController _party;
        private PlayerDash _dash;
        private PlayerSkillController _skills;
        private PlayerStatCalculator _stats;
        private PlayerBossEffects _bossEffects;
        private PlayerSatiety _satiety;
        private PlayerFoodPouch _pouch;
        private PlayerBlessings _blessingPool;
        private PlayerBuffs _buffs;
        private PlayerFarewellController _farewell;
        private PlayerInvulnerability _protection;
        private PlayerTraits _traits;
        private RoadrunnerBasicAttack _roadrunner;

        private void Awake()
        {
            _party = _player.GetComponent<PlayerPartyController>();
            _dash = _player.GetComponent<PlayerDash>();
            _skills = _player.GetComponent<PlayerSkillController>();
            _stats = _player.GetComponent<PlayerStatCalculator>();
            _bossEffects = _player.GetComponent<PlayerBossEffects>();
            _satiety = _player.GetComponent<PlayerSatiety>();
            _pouch = _player.GetComponent<PlayerFoodPouch>();
            _blessingPool = _player.GetComponent<PlayerBlessings>();
            _buffs = _player.GetComponent<PlayerBuffs>();
            _farewell = _player.GetComponent<PlayerFarewellController>();
            _protection = _player.GetComponent<PlayerInvulnerability>();
            _traits = _player.GetComponent<PlayerTraits>();
            _roadrunner = _player.GetComponent<RoadrunnerBasicAttack>();
            BindTooltips();
            if (_player.GetComponent<DeathRollSwapHint>() == null) _player.AddComponent<DeathRollSwapHint>();   // 데스롤 때 머리 위 '교대로 탈출' 안내
        }

        private void BindTooltips()
        {
            TMP_FontAsset font = _status.font;
            if (_blessingPlate != null)
                EffectTooltip.BindArea(_blessingPlate, font,
                    () => EffectTooltip.BlessingInfo(_blessingPool, _party.CurrentState));

            for (int i = 0; i < _buffIcons.Length; i++)
            {
                int slot = i;
                EffectTooltip.BindArea((RectTransform)_buffIcons[i].transform.parent, font, () =>
                {
                    if (_buffs == null || slot >= _buffs.Owned.Count) return default;
                    BuffData buff = _buffs.Owned[slot];
                    return (buff.DisplayName, buff.Description);
                });
            }
            for (int i = 0; i < _habitIcons.Length; i++)
            {
                int slot = i;
                EffectTooltip.BindArea((RectTransform)_habitIcons[i].transform.parent, font, () => HabitInfo(slot));
            }

            EffectTooltip.Bind(_statusIcon, font, () =>
            {
                AnimalCardData card = CardOf(_party.CurrentState?.Data);
                return card == null ? default : (card.TraitName, card.TraitLine);
            });
            EffectTooltip.Bind(_skillElement, font, SkillElementInfo);
            EffectTooltip.BindArea((RectTransform)_mainSkill.transform, font, () => SkillInfo(_skills.SelectedSkill));
            for (int i = 0; i < _nextSkills.Length; i++)
            {
                int offset = i + 1;
                EffectTooltip.BindArea((RectTransform)_nextSkills[i].transform, font, () =>
                {
                    int count = _skills.SkillCount;
                    int selected = _skills.SelectedIndex;
                    return selected >= 0 && count > offset ? SkillInfo(_skills.GetSkillAt((selected + offset) % count)) : default;
                });
            }
        }

        // 스킬 속성 칸: 고른 스킬이 포식 스킬이면 지금 동물 속성이 '포식 추가 효과'로 붙으므로 그 설명을, 고유 스킬이면 속성 설명을 보인다.
        private (string, string) SkillElementInfo()
        {
            Element element = _party.CurrentState?.Data.Element ?? Element.None;
            PlayerSkillBehaviour skill = _skills.SelectedSkill;
            return skill != null && _skills.IsConsumedSkill(skill)
                ? EffectTooltip.DevourInfo(element, _palette, _skills.ConsumedPoisonStacks)
                : EffectTooltip.ElementInfo(element, _palette);
        }

        private (string, string) HabitInfo(int slot)
        {
            foreach (PlayerFarewellRecord record in _farewell.History)
            {
                if (record.Method != PlayerAnimalStatus.Returned) continue;
                if (slot-- != 0) continue;
                AnimalCardData card = CardById(record.AnimalId);
                return card == null ? default : (card.TraitName, card.TraitLine);
            }
            return default;
        }

        private (string, string) SkillInfo(PlayerSkillBehaviour skill)
        {
            AnimalCardData card = CardOfSkill(skill);
            if (card == null) return default;
            // 지금 쓰면 걸리는 재사용 대기 — 스킬을 쓸 때(PlayerSkillController.TryUseSelectedSkill)와 같은 계산(버프 반영).
            // GetCooldownDuration은 마지막으로 쓴 때 기록한 값이라 한 번도 안 쓴 스킬은 0이 나왔다.
            float cooldown = _stats != null ? _stats.CalculateSkillCooldown(skill.Cooldown) : skill.Cooldown;
            return (card.SkillName, $"{card.SkillLine}\n포만감 {_skills.GetSatietyCost(skill):0.#} · 재사용 {cooldown:0.#}초");
        }

        private void OnEnable()
        {
            if (_party != null) _party.HpRestored += OnHpRestored;
            if (_blessingPool != null) _blessingPool.Triggered += OnBlessingTriggered;
        }

        private void OnDisable()
        {
            if (_party != null) _party.HpRestored -= OnHpRestored;
            if (_blessingPool != null) _blessingPool.Triggered -= OnBlessingTriggered;
        }

        private void OnHpRestored(int slot, int previousHp)
        {
            if (slot < _slots.Length && _slots[slot] != null)
                _slots[slot].PlayRecovery(_party.GetState(slot), previousHp);
        }

        private void OnBlessingTriggered()
        {
            int slot = _party.CurrentSlotIndex;
            if (slot >= 0 && slot < _slots.Length && _slots[slot] != null)
                _slots[slot].PlayBlessing(_party.GetState(slot));
        }

        private void LateUpdate()
        {
            if (!_party.IsReady) return;
            ShowSlots();
            _food.text = $"음식 {_pouch.Count}/{_pouch.Capacity}";
            ShowBlessings();
            ShowBuffs();
            string traits = TraitText(), status = StatusText();
            _status.text = traits.Length > 0 && status.Length > 0 ? $"{traits}   {status}" : traits + status;
            AnimalCardData card = CardOf(_party.CurrentState != null ? _party.CurrentState.Data : null);
            _statusIcon.sprite = card != null ? card.TraitIcon : null;
            _statusIcon.enabled = _statusIcon.sprite != null && _status.text.Length > 0;
            ShowHabits();
            int maxCharges = _dash.MaxCharges;
            string charges = maxCharges > 1 ? $"{_dash.AvailableCharges}/{maxCharges}" : "";
            _dashSlot.Show(_skin.Dash, _dash.RechargeRemaining, false, false,
                cooldownDuration: _dash.RechargeDuration, readyLabel: charges);
            ShowSkills();
        }

        // 칸 너비를 더해 가며 왼쪽부터 놓는다 → 조작 중 칸이 커지면 뒤 칸이 그만큼 밀린다. 축복 판은 마지막 칸 뒤에
        private void ShowSlots()
        {
            float swapWait = _party.SurvivingCount > 1 && !_party.IsGameOver ? _party.ManualCooldownRemaining : 0f;
            float x = _rowCorner.x;
            for (int i = 0; i < _slots.Length; i++)
            {
                PlayerAnimalState state = _party.GetState(i);
                bool current = _party.CurrentSlotIndex == i;
                _slots[i].Show(i, state, CardOf(state != null ? state.Data : null), current, current ? 0f : swapWait);
                bool departed = state != null && (state.Status == PlayerAnimalStatus.Consumed || state.Status == PlayerAnimalStatus.Returned);
                _slots[i].SetTooltipElement(state?.Data.Element ?? Element.None, _palette, state != null && !departed, _skills.ConsumedPoisonStacks);
                _slots[i].Rect.anchoredPosition = new Vector2(x, _rowCorner.y);
                x += _slots[i].Rect.sizeDelta.x + _slotGap;
            }
            _blessingPlate.anchoredPosition = new Vector2(x, _rowCorner.y);
        }

        // 축복: 최대 개수만큼 점을 가운데 맞춰 놓고, 가진 만큼 켜진 그림
        private void ShowBlessings()
        {
            int max = _blessingPool.Maximum;
            for (int i = 0; i < _blessingDots.Length; i++)
            {
                Image dot = _blessingDots[i];
                dot.gameObject.SetActive(i < max);
                if (i >= max) continue;
                dot.sprite = i < _blessingPool.Count ? _skin.BlessingOn : _skin.BlessingOff;
                Vector2 at = dot.rectTransform.anchoredPosition;
                dot.rectTransform.anchoredPosition = new Vector2((i - (max - 1) * 0.5f) * _blessingDotSpacing, at.y);
            }
        }

        // 얻은 버프의 아이콘을 아래부터 위로(마우스 올림 설명은 정보창 단계에서)
        private void ShowBuffs()
        {
            int owned = _buffs != null ? _buffs.Owned.Count : 0;
            for (int i = 0; i < _buffIcons.Length; i++)
            {
                bool on = i < owned;
                _buffIcons[i].transform.parent.gameObject.SetActive(on);
                if (!on) continue;
                Sprite icon = _buffs.Owned[i].Icon;
                _buffIcons[i].sprite = icon;
                _buffIcons[i].enabled = icon != null;
            }
        }

        private AnimalCardData CardOf(PlayerAnimalData animal)
        {
            if (animal == null) return null;
            foreach (AnimalCardData card in _animals)
                if (card != null && card.Animal == animal) return card;
            return null;
        }

        private string StatusText()
        {
            var text = new StringBuilder();
            if (_bossEffects != null) _bossEffects.AppendStatus(text);
            if (_protection.IsInvulnerable)
            {
                float remaining = _protection.ProtectionRemaining;
                text.Append(remaining > 0f ? $"무적 {remaining:0.0}초" : "무적");
            }
            return text.ToString().TrimEnd();
        }

        private string TraitText()
        {
            var text = new StringBuilder();
            if (_traits.HasTrait(PlayerTraitKind.FoxFire)) text.Append("여우불   ");
            if (_traits.HasTrait(PlayerTraitKind.TurtlePurification))
                text.Append($"정화 효율 +{_traits.PurificationSpeedMultiplier - 1f:0%}   ");
            if (_traits.HasTrait(PlayerTraitKind.RhinoImpact)) text.Append("탄력 공격   ");
            if (_traits.HasTrait(PlayerTraitKind.WindStep)) text.Append("대시 2연속   ");
            if (_traits.HasTrait(PlayerTraitKind.PoisonFangs)) text.Append("맹독 송곳니   ");
            if (_traits.HasTrait(PlayerTraitKind.PlatypusOpening)) text.Append("빈틈 감지   ");
            if (_roadrunner != null && _roadrunner.isActiveAndEnabled)
                text.Append(_roadrunner.NextAttackIsFinisher ? "강화타 준비" : $"적중 {_roadrunner.NormalHitCount}");
            return text.ToString().TrimEnd();
        }

        // 큰 스킬 원: 지금 고른 스킬 그림, 교대 직후 제한이면 자물쇠, 포만감이 모자라면 어둡게. 보조 원: 그다음 스킬들(SFR-011 순서)
        private void ShowSkills()
        {
            PlayerSkillBehaviour selected = _skills.SelectedSkill;
            bool lowSatiety = selected != null && (_party.IsGameOver || !_satiety.CanSpend(_skills.GetSatietyCost(selected)));
            Element element = _party.CurrentState != null ? _party.CurrentState.Data.Element : Element.None;
            Sprite ring = _skin.SkillElementRing(element);
            _mainSkill.Show(SkillIcon(selected), selected != null ? _skills.CooldownRemaining : 0f,
                _party.IsSwapPaused || (_bossEffects != null && _bossEffects.BlocksSkill), lowSatiety, ring,
                cooldownDuration: selected != null ? _skills.GetCooldownDuration(selected.SkillId) : 0f);
            ShowElement(element, ring != null);

            int count = _skills.SkillCount;
            int current = _skills.SelectedIndex;
            for (int i = 0; i < _nextSkills.Length; i++)
            {
                bool owned = current >= 0 && count > i + 1;   // 스킬 1·2·3개 → 보조 원 0·1·2개
                _nextSkills[i].gameObject.SetActive(owned);
                if (!owned) continue;
                PlayerSkillBehaviour skill = _skills.GetSkillAt((current + i + 1) % count);
                _nextSkills[i].Show(SkillIcon(skill), _skills.GetCooldownRemaining(skill.SkillId), false, false,
                    cooldownDuration: _skills.GetCooldownDuration(skill.SkillId));
            }
        }

        // 테두리는 스킬 종류와 상관없이 지금 조작 중인 동물의 속성: 속성 색으로 살짝 물들이고, 위에 속성 아이콘 배지
        private void ShowElement(Element element, bool hasRing)
        {
            ElementPalette.Entry entry = _palette != null ? _palette.Find(element) : null;
            _skillRing.color = !hasRing && entry != null ? Color.Lerp(Color.white, entry.Color, _ringTint) : Color.white;
            Sprite icon = _skin.ElementIcon(element);
            _skillElement.sprite = icon;
            _skillElement.transform.parent.gameObject.SetActive(icon != null);
        }

        // 귀향으로 습성을 얻은 칸만 표시한다.
        private void ShowHabits()
        {
            int shown = 0;
            foreach (PlayerFarewellRecord record in _farewell.History)
            {
                if (record.Method != PlayerAnimalStatus.Returned || shown >= _habitIcons.Length) continue;
                AnimalCardData card = CardById(record.AnimalId);
                Image icon = _habitIcons[shown++];
                icon.sprite = card != null ? card.TraitIcon : null;
                icon.enabled = icon.sprite != null;
                icon.transform.parent.gameObject.SetActive(true);
            }
            for (int i = shown; i < _habitIcons.Length; i++)
                _habitIcons[i].transform.parent.gameObject.SetActive(false);
        }

        // 스킬 → 둥근 스킬 그림. 스킬 이름표(SkillId)가 동물 이름표로 시작한다(FoxFireLeap → Fox) → 그 동물의 카드 데이터
        private Sprite SkillIcon(PlayerSkillBehaviour skill)
        {
            AnimalCardData card = CardOfSkill(skill);
            return card != null ? card.SkillRound : null;   // ScriptableObject라 ?. 대신 null 비교(팀 규칙)
        }

        private AnimalCardData CardOfSkill(PlayerSkillBehaviour skill)
        {
            if (skill == null || string.IsNullOrEmpty(skill.SkillId)) return null;
            foreach (AnimalCardData card in _animals)
                if (card != null && card.Animal != null && skill.SkillId.StartsWith(card.Animal.AnimalId, System.StringComparison.Ordinal))
                    return card;
            return null;
        }

        internal AnimalCardData CardById(string animalId)
        {
            foreach (AnimalCardData card in _animals)
                if (card != null && card.Animal != null && card.Animal.AnimalId == animalId) return card;
            return null;
        }

        public string Summary()
        {
            var text = new StringBuilder();
            string traits = TraitText();
            text.AppendLine("습성  " + (traits.Length > 0 ? traits : "없음"));
            for (int i = 0; i < _skills.SkillCount; i++)
            {
                var skill = _skills.GetSkillAt(i);
                text.AppendLine($"{(_skills.IsConsumedSkill(skill) ? "포식" : "고유")}  {SkillName(skill)} · {CooldownText(_skills.GetCooldownRemaining(skill.SkillId))}");
            }
            return text.ToString().TrimEnd();
        }

        private static string CooldownText(float seconds) => seconds > 0f ? $"{seconds:0.0}초" : "준비";

        internal static string SkillName(PlayerSkillBehaviour skill) => skill switch
        {
            FoxLeapSkill => "도약",
            WindGatherSkill => "돌풍 모으기",
            CobraShotSkill => "독니 사격",
            TurtleShieldSkill => "자기보호",
            RhinoChargeSkill => "대지 돌진",
            PlatypusPulseSkill => "감지 파동",
            _ => skill.SkillId
        };

        public static string ElementName(Element element) => element switch
        {
            Element.Fire => "불", Element.Water => "물", Element.Earth => "땅",
            Element.Wind => "바람", Element.Electric => "전기", Element.Poison => "독", _ => "무속성"
        };
    }
}
