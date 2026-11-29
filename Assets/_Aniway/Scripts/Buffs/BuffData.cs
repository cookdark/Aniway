using UnityEngine;

namespace AniWay
{
    /// <summary>버프 하나: 화면에 보일 글(이름·효과·대상·분류)과 그림·추천 동물, 바꾸는 수치 종류와 크기.
    /// 카드의 설명 '최대 HP 증가 +20%'는 Effect와 Amount로 만든다 → Inspector에서 수치만 바꿔도 보이는 글과 실제 적용이 어긋나지 않는다.</summary>
    [CreateAssetMenu(menuName = "AniWay/Buffs/Buff", fileName = "Buff_")]
    public class BuffData : ScriptableObject
    {
        public string DisplayName = "버프";
        [Tooltip("효과 설명. 수치는 적지 않는다(카드에 Amount로 붙는다)")]
        public string Effect = "효과";
        [Tooltip("누구에게 걸리는지. 1스테이지 버프는 모두 파티 전체")]
        public string Target = "파티 전체";
        [Tooltip("카드 그림. 비워 두면 카드의 빈 그림 칸 색으로 보인다")]
        public Sprite Icon;
        [Tooltip("카드의 분류(기본공격·스킬·생존)")]
        public BuffCategory Category;
        [Tooltip("잘 맞는 동물(추천). 버프 창에는 지금 파티에서 살아 있는 동물만 보인다")]
        public PlayerAnimalData[] Recommended = new PlayerAnimalData[0];
        public BuffStat Stat;
        [Tooltip("크기. 0.2 = 20%")]
        [Range(0f, 1f)] public float Amount = 0.2f;
        [Min(0)] public int BonusDamage;
        [Min(0f)] public float Radius;
        [Range(0f, 360f)] public float Angle;
        [Min(0f)] public float Cooldown;

        /// <summary>줄이는 버프(재사용 대기·포만감 비용)인지. 카드에 −로 보인다.</summary>
        public bool Lowers => Stat is BuffStat.SkillCooldown or BuffStat.SkillCost or BuffStat.SlowHunger
            or BuffStat.QuickDodge or BuffStat.AlternatingSkills;

        /// <summary>카드에 보일 수치. 예: +20%, −15%</summary>
        private string PercentText => $"{(Lowers ? "−" : "+")}{Mathf.RoundToInt(Amount * 100f)}%";

        /// <summary>카드 설명: 효과 + 수치. 예: 최대 HP 증가 +20%</summary>
        public string AmountText => Stat switch
        {
            BuffStat.SplitShot or BuffStat.FollowThrough or BuffStat.Ricochet or BuffStat.OverflowShield => $"{Amount:0%}",
            BuffStat.ReserveDash => "2회",
            BuffStat.HuntingFlow => "초기화",
            BuffStat.ShieldPulse or BuffStat.VenomBurst or BuffStat.PurificationReward => $"{BonusDamage}",
            _ => PercentText,
        };

        public string Description => Stat switch
        {
            BuffStat.SplitShot => $"{Effect} · 탄 피해 {AmountText}",
            BuffStat.FollowThrough => $"{Effect} · 피해 {AmountText} · 범위 {Radius:0.#}m",
            BuffStat.HuntingFlow => Effect,
            // 큰길달리기새 습성(대시 2연속)과 같이 있으면 연속 3번(PlayerDash.ChainMax)
            BuffStat.ReserveDash => $"{Effect} · 최대 {AmountText} · 큰길달리기새 습성과 함께면 3회",
            BuffStat.ShieldPulse => $"{Effect} · 피해 {AmountText} · 반경 {Radius:0.#}m",
            BuffStat.VenomBurst => $"{Effect} · 피해 {AmountText} · 재사용 {Cooldown:0.#}초",
            BuffStat.PurificationReward => $"{Effect} · HP +{AmountText}",
            BuffStat.Ricochet => $"{Effect} · 피해 {AmountText} · {Radius:0.#}m",
            BuffStat.FocusedHunt => $"{Effect} · 적중당 {AmountText} · 최대 +{Amount * BonusDamage:0%}",
            BuffStat.LongThreat => $"{Effect} · {Radius:0.#}m 이상 · 피해 {AmountText}",
            BuffStat.ClosePressure => $"{Effect} · {Radius:0.#}m · 피해 {AmountText}",
            BuffStat.OverflowShield => $"{Effect} · {AmountText} · 최대 {BonusDamage} · {Cooldown:0.#}초",
            _ => $"{Effect} {AmountText}",
        };

        /// <summary>카드 분류 알약 안의 글자</summary>
        public string CategoryName => Category switch
        {
            BuffCategory.BasicAttack => "기본공격",
            BuffCategory.Skill => "스킬",
            BuffCategory.Survival => "생존",
            _ => "",
        };
    }
}
