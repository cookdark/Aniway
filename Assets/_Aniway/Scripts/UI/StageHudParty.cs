using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    [DefaultExecutionOrder(220)]
    public sealed class StageHudParty : MonoBehaviour
    {
        [SerializeField] private GameObject _player;
        [SerializeField] private StageHudPartySlot[] _slots;
        [SerializeField] private TMP_Text _food, _blessings, _status, _traitsLabel, _dashLabel, _skillLabel, _swapLabel;
        [SerializeField] private TMP_Text[] _secondarySkills;
        [SerializeField] private Image _skillFrame;

        private PlayerPartyController _party;
        private PlayerDash _dash;
        private PlayerSkillController _skills;
        private PlayerSatiety _satiety;
        private PlayerStatCalculator _stats;
        private PlayerFoodPouch _pouch;
        private PlayerBlessings _blessingPool;
        private PlayerInvulnerability _protection;
        private PlayerShield _shield;
        private PlayerTraits _traits;
        private FoxFireTrait _fox;
        private RhinoImpactTrait _rhino;
        private TurtleShellTrait _turtle;
        private RoadrunnerBasicAttack _roadrunner;

        private void Awake()
        {
            _party = _player.GetComponent<PlayerPartyController>();
            _dash = _player.GetComponent<PlayerDash>();
            _skills = _player.GetComponent<PlayerSkillController>();
            _satiety = _player.GetComponent<PlayerSatiety>();
            _stats = _player.GetComponent<PlayerStatCalculator>();
            _pouch = _player.GetComponent<PlayerFoodPouch>();
            _blessingPool = _player.GetComponent<PlayerBlessings>();
            _protection = _player.GetComponent<PlayerInvulnerability>();
            _shield = _player.GetComponent<PlayerShield>();
            _traits = _player.GetComponent<PlayerTraits>();
            _fox = _player.GetComponent<FoxFireTrait>();
            _rhino = _player.GetComponent<RhinoImpactTrait>();
            _turtle = _player.GetComponent<TurtleShellTrait>();
            _roadrunner = _player.GetComponent<RoadrunnerBasicAttack>();
        }

        private void LateUpdate()
        {
            if (!_party.IsReady) return;
            for (int i = 0; i < _slots.Length; i++)
                _slots[i].Show(i, _party.GetState(i), _party.CurrentSlotIndex == i);
            _food.text = $"음식 {_pouch.Count}/{_pouch.Capacity}   [F]";
            _blessings.text = $"축복\n{_blessingPool.Count}/{_blessingPool.Maximum}";
            _swapLabel.text = _party.IsGameOver ? "파티 전투 불능"
                : _party.SurvivingCount <= 1 ? "교대할 동물 없음"
                : _party.ManualCooldownRemaining > 0f ? $"교대 대기 {_party.ManualCooldownRemaining:0.0}초" : "교대 [1 · 2 · 3]";
            _status.text = StatusText();
            _traitsLabel.text = TraitText();
            _dashLabel.text = "대시\n[Space]\n" + (_dash.IsDashing ? "대시 중" : CooldownText(_dash.CooldownRemaining));
            UpdateSkills();
        }

        private string StatusText()
        {
            var text = new StringBuilder();
            if (_shield != null && _shield.Total > 0) text.Append($"보호막 {_shield.Total}   ");
            if (_protection.IsInvulnerable)
            {
                float remaining = _protection.ProtectionRemaining;
                text.Append(remaining > 0f ? $"무적 {remaining:0.0}초" : "무적");
            }
            return text.ToString();
        }

        private string TraitText()
        {
            var text = new StringBuilder();
            if (_traits.HasTrait(PlayerTraitKind.FoxFire) && _fox != null)
                text.Append(_fox.IsReady ? "여우불 준비   " : $"여우불 {_fox.Remaining:0.0}초   ");
            if (_traits.HasTrait(PlayerTraitKind.TurtleShell) && _turtle != null)
                text.Append(_turtle.IsProtected ? "움츠리기 활성   " : $"움츠리기 {_turtle.Remaining:0.0}초   ");
            if (_traits.HasTrait(PlayerTraitKind.RhinoImpact) && _rhino != null)
                text.Append(_rhino.IsReady ? "탄력 공격 준비   " : $"탄력 공격 {_rhino.Distance:0.0}m   ");
            if (_traits.HasTrait(PlayerTraitKind.WindStep)) text.Append("칼바람 걸음   ");
            if (_traits.HasTrait(PlayerTraitKind.PoisonFangs)) text.Append("맹독 송곳니   ");
            if (_traits.HasTrait(PlayerTraitKind.PlatypusOpening)) text.Append("빈틈 감지   ");
            if (_roadrunner != null && _roadrunner.isActiveAndEnabled)
                text.Append(_roadrunner.NextAttackIsFinisher ? "강화타 준비" : $"적중 {_roadrunner.NormalHitCount}");
            return text.ToString().TrimEnd();
        }

        private void UpdateSkills()
        {
            var selected = _skills.SelectedSkill;
            Element element = _party.CurrentState != null ? _party.CurrentState.Data.Element : Element.None;
            _skillFrame.color = ElementColor(element);
            _skillLabel.text = selected == null ? "스킬 없음"
                : $"{SkillName(selected)}\n{(_skills.IsConsumedSkill(selected) ? "포식" : "고유")} · {ElementName(element)}\n{SkillState(selected)}\n[우클릭]";

            int count = _skills.SkillCount;
            int current = _skills.SelectedIndex;
            for (int i = 0; i < _secondarySkills.Length; i++)
            {
                TMP_Text label = _secondarySkills[i];
                label.transform.parent.gameObject.SetActive(current >= 0 && count > i + 1);
                if (current < 0 || count <= i + 1) continue;
                var skill = _skills.GetSkillAt((current + i + 1) % count);
                string key = i == 1 ? "E" : count == 2 ? "Q / E" : "Q";
                label.text = $"[{key}] {SkillName(skill)}\n{CooldownText(_skills.GetCooldownRemaining(skill.SkillId))}";
            }
        }

        private string SkillState(PlayerSkillBehaviour skill)
        {
            if (_party.IsGameOver) return "사용 불가";
            if (_party.IsSkillLocked) return $"잠김 {_party.SkillLockRemaining:0.0}초";
            if (_skills.IsBusy) return "사용 중";
            if (_skills.CooldownRemaining > 0f) return CooldownText(_skills.CooldownRemaining);
            float cost = _stats.CalculateSkillSatietyCost(skill.SatietyCost);
            return _satiety.CanSpend(cost) ? $"준비 · 비용 {cost:0.#}" : $"포만감 부족 · 비용 {cost:0.#}";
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
            FoxLeapSkill => "여우불 도약",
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

        private static Color ElementColor(Element element) => element switch
        {
            Element.Fire => new Color(.86f, .39f, .21f), Element.Water => new Color(.25f, .58f, .91f),
            Element.Earth => new Color(.68f, .44f, .27f), Element.Wind => new Color(.42f, .7f, .33f),
            Element.Electric => new Color(.85f, .71f, .23f), Element.Poison => new Color(.66f, .42f, .78f),
            _ => new Color(.35f, .4f, .45f)
        };
    }
}
