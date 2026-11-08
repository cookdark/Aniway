using UnityEngine;

namespace AniWay
{
    /// <summary>시작 화면(타이틀·동물 선택·설정)의 그림 목록. 그림이 비어 있으면 임시 상자로 그린다.
    /// 메뉴 'AniWay → 시작 화면 디자인 입히기'가 UI/Sprites/Start 폴더의 같은 이름 그림으로 빈 칸을 채우고 화면에 입힌다.
    /// Inspector에서 그림을 바꾼 뒤 메뉴를 다시 누르면 화면에 반영된다. 자리(배치)는 코드(TitleScreenLayout)에 있다.</summary>
    [CreateAssetMenu(menuName = "AniWay/UI/Menu Skin", fileName = "MenuSkin")]
    public class MenuSkin : ScriptableObject
    {
        [Header("타이틀")]
        [Tooltip("title_bg — 화면 전체 배경(1920×1080)")]
        public Sprite TitleBackground;
        [Tooltip("title_panel — 왼쪽 판(덩굴·동물·로고 포함, 버튼 빼고)")]
        public Sprite TitlePanel;

        [Header("버튼 — 세 모양은 같은 크기(메뉴가 가운데 맞춰 맞춘다), 글자 없이")]
        [Tooltip("button_normal — 평소")]
        public Sprite ButtonNormal;
        [Tooltip("button_hover — 마우스를 올렸을 때(빛)")]
        public Sprite ButtonHover;
        [Tooltip("button_pressed — 눌렀을 때")]
        public Sprite ButtonPressed;

        [Header("동물 카드 — 두 모양, 글자·그림 없이")]
        [Tooltip("card_normal — 평소. 마우스를 올리면 코드가 살짝 밝게 덮는다")]
        public Sprite CardNormal;
        [Tooltip("card_selected — 고른 카드(금색 틀)")]
        public Sprite CardSelected;
        [Tooltip("card_hover — 메뉴가 card_normal에서 만드는 같은 모양의 흰 그림(마우스 올림 덮개). 손으로 고치지 않는다")]
        public Sprite CardHover;
        [Tooltip("badge_round — 고른 번호 배지(숫자는 글자로 위에 올린다)")]
        public Sprite CardBadge;

        public bool HasButtonArt => ButtonNormal != null;
    }
}
