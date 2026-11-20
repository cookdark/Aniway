using UnityEngine;

namespace AniWay
{
    /// <summary>동물 선택 카드에 보여 줄 글자와 그림. 이름·속성·HP는 동물 데이터(플레이어 담당)에서 읽고, 여기에는 화면 글자만 둔다.
    /// 한 줄 설명은 명세서 SFR-006·007 표의 '한 줄 효과', 기본 공격은 SFR-045 표의 특징, 적 성향은 SFR-019 표 그대로다.</summary>
    [CreateAssetMenu(menuName = "AniWay/UI/Animal Card Data", fileName = "Card_")]
    public class AnimalCardData : ScriptableObject
    {
        public PlayerAnimalData Animal;
        [Tooltip("카드용 픽셀 그림(UI/Sprites/Start/Portraits). 비어 있으면 동물 데이터의 몸 색 상자를 보여 준다")]
        public Sprite Portrait;
        [Tooltip("동물 선택 화면에서만 쓰는 초상. 비어 있으면 공용 초상을 사용한다")]
        public Sprite SelectionPortrait;
        public Sprite CorruptedPortrait;
        [Header("기본 공격 (SFR-045)")]
        public string BasicAttackLine;

        [Header("고유 스킬 (SFR-006)")]
        public string SkillName;
        [Tooltip("스킬 아이콘(작별 창 포식 카드). 메뉴가 UI/Sprites/Game/Farewell/Icons/skill_동물.png로 빈 칸을 채운다")]
        public Sprite SkillIcon;
        [Tooltip("둥근 스킬 그림(HUD 스킬 원 안). 메뉴 'HUD 디자인 입히기'가 UI/Sprites/Game/Hud/Skills/skill_round_동물.png로 빈 칸을 채운다")]
        public Sprite SkillRound;
        [TextArea] public string SkillLine;

        [Header("습성 (SFR-007)")]
        public string TraitName;
        [Tooltip("습성 아이콘(작별 창 귀향 카드). 메뉴가 Icons/habit_동물.png로 빈 칸을 채운다")]
        public Sprite TraitIcon;
        [TextArea] public string TraitLine;

        [Header("적 버전 (SFR-019)")]
        [Tooltip("'이번 판의 적' 칸에 보여 줄 성향 한 줄")]
        public string EnemyStyle;
    }
}
