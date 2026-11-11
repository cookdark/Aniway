using System;
using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>이번 판에 얻은 버프 목록. 버프는 파티 전체에 걸리고 작별 뒤에도 남는다.
    /// 목록이 바뀔 때마다 목록 전체로 처음부터 다시 계산해 PlayerStatCalculator에 넣는다 → 몇 번을 다시 계산해도 쌓이지 않는다.
    /// 보스 뒤 버프 창도 여기서 연다: 창 프리팹과 스테이지별 후보군이 PlayerBase 프리팹에 연결돼 있어서 씬마다 따로 놓고 연결하지 않아도 된다.
    /// 목록은 지금 이 몸체에 있다(1스테이지는 씬 하나). 스테이지가 씬으로 나뉘면 _owned만 RunSetup 같은 static 보관함으로 옮기면 된다.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerStatCalculator), typeof(PlayerPartyController))]
    public sealed class PlayerBuffs : MonoBehaviour
    {
        [Tooltip("버프 선택 창 프리팹. 처음 고를 때 씬에 하나 만든다")]
        [SerializeField] private BuffSelectPanel _panelPrefab;
        [Tooltip("스테이지별 후보군. 각 후보군의 Stage 번호로 찾는다")]
        [SerializeField] private StageBuffPool[] _pools = new StageBuffPool[0];

        private readonly List<BuffData> _owned = new List<BuffData>();
        private PlayerStatCalculator _stats;
        private PlayerPartyController _party;
        private BuffSelectPanel _panel;
        private PlayerStageBuffEffects _effects;

        internal BuffData Find(BuffStat stat) => _owned.Find(buff => buff.Stat == stat);

        public IReadOnlyList<BuffData> Owned => _owned;
        public bool IsChoosing => _panel != null && _panel.IsOpen;

        /// <summary>적용 코드가 연결된 수치 종류인지. 아니면 후보에 내지 않는다(보이기만 하고 적용 안 되는 버프가 없게).</summary>
        public static bool IsConnected(BuffStat stat)
        {
            switch (stat)
            {
                case BuffStat.MaxHp:
                case BuffStat.BasicDamage:
                case BuffStat.AttackSpeed:
                case BuffStat.SkillPower:
                case BuffStat.SkillCooldown:
                case BuffStat.SkillCost:
                case BuffStat.SplitShot:
                case BuffStat.FollowThrough:
                case BuffStat.SkillCombo:
                case BuffStat.ReserveDash:
                case BuffStat.ShieldPulse:
                case BuffStat.VenomBurst:
                case BuffStat.LightStep:
                case BuffStat.SlowHunger:
                case BuffStat.HeartyMeal:
                case BuffStat.PurificationReward:
                case BuffStat.QuickDodge:
                case BuffStat.Ricochet:
                case BuffStat.FocusedHunt:
                case BuffStat.ControlOpening:
                case BuffStat.HuntingFlow:
                case BuffStat.LongThreat:
                case BuffStat.ClosePressure:
                case BuffStat.AlternatingSkills:
                case BuffStat.PurificationCounter:
                case BuffStat.OverflowShield:
                    return true;
                default:
                    return false;
            }
        }

        private void Awake()
        {
            _stats = GetComponent<PlayerStatCalculator>();
            _party = GetComponent<PlayerPartyController>();
            _effects = GetComponent<PlayerStageBuffEffects>();
        }

        // 파티가 Awake에서 동물 상태를 만든 뒤에 한 번 맞춘다(목록이 씬을 넘어 이어질 때를 위해)
        private void Start() => Apply();

        /// <summary>그 스테이지의 버프 창을 연다. 후보군이나 창 프리팹이 없으면 false → 부른 쪽은 버프 없이 넘어간다.</summary>
        public bool TryOpenSelection(int stage, Action chosen)
        {
            StageBuffPool pool = FindPool(stage);
            if (pool == null || _panelPrefab == null)
            {
                Debug.LogWarning($"PlayerBuffs: {stage}스테이지 후보군이나 버프 창 프리팹이 비어 있어 버프 선택을 건너뜁니다.", this);
                return false;
            }
            if (_panel == null) _panel = Instantiate(_panelPrefab);   // 창은 자기 캔버스가 있어 씬 맨 위에 만든다
            return _panel.Open(this, pool, chosen);
        }

        public StageBuffPool FindPool(int stage)
        {
            foreach (StageBuffPool pool in _pools)
                if (pool != null && pool.Stage == stage) return pool;
            return null;
        }

        /// <summary>버프 하나를 얻는다. Console에 바뀌기 전 → 후 값을 적는다.</summary>
        public bool Add(BuffData buff)
        {
            if (buff == null || !IsConnected(buff.Stat)) return false;
            string before = Describe(buff.Stat);
            _owned.Add(buff);
            Apply();
            Debug.Log($"[버프] {buff.DisplayName} {buff.AmountText}: {before} → {Describe(buff.Stat)}", this);
            return true;
        }

        /// <summary>모두 지운다(시험용).</summary>
        public void Clear()
        {
            _owned.Clear();
            if (_effects != null) _effects.Clear();
            Apply();
        }

        /// <summary>같은 종류 버프의 크기를 더한 값. 예: 20% 두 개면 0.4</summary>
        public float Total(BuffStat stat)
        {
            float sum = 0f;
            foreach (BuffData buff in _owned)
                if (buff.Stat == stat) sum += buff.Amount;
            return sum;
        }

        // 늘리는 배율은 1 + 합, 줄이는 배율은 1 − 합. 피해·위력은 증가분(합)을 그대로 넘긴다 → 최종타 같은 다른 배율과 더하려고
        private void Apply()
        {
            _stats.SetSkillMultipliers(1f - Total(BuffStat.SkillCooldown), 1f - Total(BuffStat.SkillCost));
            _stats.SetCombatMultipliers(1f + Total(BuffStat.MaxHp), Total(BuffStat.BasicDamage),
                1f + Total(BuffStat.AttackSpeed), Total(BuffStat.SkillPower));
            _stats.SetMovementMultipliers(1f + Total(BuffStat.LightStep), 1f,
                Mathf.Max(.1f, 1f - Total(BuffStat.QuickDodge)));
            _party.SetMaxHpMultiplier(_stats.MaxHpMultiplier);
        }

        /// <summary>수치 하나를 글로 적는다. Console 기록과 시험 화면에서 쓴다.</summary>
        public string Describe(BuffStat stat)
        {
            switch (stat)
            {
                case BuffStat.MaxHp: return $"최대 HP ×{_stats.MaxHpMultiplier:0.00}{CurrentHpText()}";
                case BuffStat.BasicDamage: return $"기본 공격 피해 +{_stats.BasicDamageBonus:0%}";
                case BuffStat.AttackSpeed: return $"공격 간격 ÷{_stats.AttackSpeedMultiplier:0.00}";
                case BuffStat.SkillPower: return $"스킬 위력 +{_stats.SkillPowerBonus:0%}";
                case BuffStat.SkillCooldown: return $"스킬 재사용 대기 ×{_stats.SkillCooldownMultiplier:0.00}";
                case BuffStat.SkillCost: return $"스킬 포만감 비용 ×{_stats.SkillSatietyCostMultiplier:0.00}";
                default:
                    var buff = Find(stat);
                    return buff != null ? buff.Description : "없음";
            }
        }

        private string CurrentHpText()
        {
            PlayerAnimalState state = _party.CurrentState;
            return state != null ? $" (지금 동물 HP {state.Hp}/{state.MaxHp})" : "";
        }
    }
}
