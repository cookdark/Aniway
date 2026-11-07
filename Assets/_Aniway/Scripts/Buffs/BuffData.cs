using UnityEngine;

namespace AniWay
{
    /// <summary>버프 하나: 화면에 보일 글(이름·효과·대상)과 그림, 바꾸는 수치 종류와 크기.
    /// 카드의 '+20%'는 Amount로 만든다 → Inspector에서 수치만 바꿔도 보이는 글과 실제 적용이 어긋나지 않는다.</summary>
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
        public BuffStat Stat;
        [Tooltip("크기. 0.2 = 20%")]
        [Range(0f, 1f)] public float Amount = 0.2f;

        /// <summary>줄이는 버프(재사용 대기·포만감 비용)인지. 카드에 −로 보인다.</summary>
        public bool Lowers => Stat == BuffStat.SkillCooldown || Stat == BuffStat.SkillCost;

        /// <summary>카드에 보일 수치. 예: +20%, −15%</summary>
        public string AmountText => $"{(Lowers ? "−" : "+")}{Mathf.RoundToInt(Amount * 100f)}%";
    }
}
