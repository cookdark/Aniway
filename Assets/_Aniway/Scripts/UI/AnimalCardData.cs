using UnityEngine;

namespace AniWay
{
    /// <summary>동물 선택 카드에 보여 줄 글자와 그림. 이름·속성·HP는 동물 데이터(플레이어 담당)에서 읽고, 여기에는 화면 글자만 둔다.
    /// 한 줄 설명은 명세서 SFR-006·007 표의 '한 줄 효과', 적 성향은 SFR-019 표 그대로다.</summary>
    [CreateAssetMenu(menuName = "AniWay/UI/Animal Card Data", fileName = "Card_")]
    public class AnimalCardData : ScriptableObject
    {
        public PlayerAnimalData Animal;
        [Tooltip("원본 48px 그림. 비어 있으면 동물 데이터의 몸 색 상자를 보여 준다")]
        public Sprite Portrait;

        [Header("고유 스킬 (SFR-006)")]
        public string SkillName;
        [TextArea] public string SkillLine;

        [Header("습성 (SFR-007)")]
        public string TraitName;
        [TextArea] public string TraitLine;

        [Header("적 버전 (SFR-019)")]
        [Tooltip("'이번 판의 적' 칸에 보여 줄 성향 한 줄")]
        public string EnemyStyle;
    }
}
