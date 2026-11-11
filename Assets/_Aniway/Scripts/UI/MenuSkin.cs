using UnityEngine;

namespace AniWay
{
    /// <summary>메뉴 화면(타이틀·동물 선택·설정)과 게임 안 창(버프 선택·일시정지·작별)의 그림 목록. 그림이 비어 있으면 임시 상자로 그린다.
    /// 메뉴 'AniWay → 시작 화면 디자인 입히기'·'게임 안 창 디자인 입히기'가 UI/Sprites/Start·Game 폴더의 같은 이름 그림으로 빈 칸을 채우고 화면에 입힌다.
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
        public Sprite CardCorrupted;
        [Tooltip("card_hover — 메뉴가 card_normal에서 만드는 같은 모양의 흰 그림(마우스 올림 덮개). 손으로 고치지 않는다")]
        public Sprite CardHover;
        [Tooltip("badge_round — 고른 번호 배지(숫자는 글자로 위에 올린다)")]
        public Sprite CardBadge;

        [Header("설정 창 — 탭·내용 상자 그림에는 글자·아이콘·줄이 들어 있다. 코드는 그 위에 버튼만 올린다")]
        [Tooltip("settings_window — 바깥 창(제목 '설정' 포함)")]
        public Sprite SettingsWindow;
        public Sprite TabSoundNormal;      // tab_sound_normal — 소리 탭(아이콘·글자 포함)
        public Sprite TabSoundSelected;    // tab_sound_selected — 고른 모양(금색)
        public Sprite TabScreenNormal;     // tab_screen_normal
        public Sprite TabScreenSelected;   // tab_screen_selected
        public Sprite TabKeysNormal;       // tab_keys_normal
        public Sprite TabKeysSelected;     // tab_keys_selected
        [Tooltip("content_sound — 소리 탭 내용(줄 이름·◆·구분선 포함)")]
        public Sprite ContentSound;
        [Tooltip("content_screen — 화면 탭 내용(줄 이름·설명 포함)")]
        public Sprite ContentScreen;
        [Tooltip("content_keys — 조작키 탭 내용(줄 이름 13줄·ESC 안내 포함)")]
        public Sprite ContentKeys;
        public Sprite SmallButton;         // small_button — −/+ (글자는 코드)
        public Sprite KeyButton;           // key_button — 키 칸·해상도 버튼
        public Sprite ToggleOn;            // toggle_on — 켜짐(글자 on은 코드)
        public Sprite ToggleOff;           // toggle_off — 꺼짐
        public Sprite BottomButton;        // bottom_button — 세팅 초기화·취소
        public Sprite BottomButtonBig;     // bottom_button_big — 확인(없으면 bottom_button)
        public Sprite MouseLeft;           // icon_mouse_left — 조작키 목록의 좌클릭
        public Sprite MouseRight;          // icon_mouse_right — 우클릭

        [Header("버프 선택 창 — 글자 없이(제목·분류·'추천'은 코드가 글자로 올린다)")]
        public Sprite BuffTitle;           // buff_title — 빈 제목판
        public Sprite BuffCardNormal;      // buff_card_normal — 평소 카드(아이콘 액자·분류 알약·구분선·추천 알약 포함)
        public Sprite BuffCardSelected;    // buff_card_selected — 고른 카드(밝은 테)
        public Sprite RecommendFrame;      // rec_frame — 추천 동물 빈 액자

        [Header("일시정지 창 — 제목·버튼 글자는 코드(버튼은 타이틀 버튼 그림을 다시 쓴다)")]
        [Tooltip("pause_panel — 게임 메뉴 판(제목 글자 없이). 나중에 게임 오버 창도 같은 판을 쓴다")]
        public Sprite PausePanel;

        [Header("작별 창 — 글자·숫자·아이콘은 코드가 올린다. 동물별 스킬·습성 아이콘은 동물 카드 데이터에")]
        public Sprite FarewellFrame;           // farewell_frame — 바깥 창(제목판 모양 포함, 글자 없음)
        public Sprite FarewellSlotNormal;      // farewell_slot_normal — 동물 칸
        public Sprite FarewellSlotSelected;    // farewell_slot_selected — 고른 동물 칸(밝은 테)
        public Sprite FarewellBadge;           // farewell_badge — 번호 배지
        public Sprite FarewellBarHp;           // farewell_bar_hp — HP 막대(빈 바탕은 코드가 어둡게 깐다)
        public Sprite FarewellBarHunger;       // farewell_bar_hunger — 포만감 막대
        public Sprite FarewellDevourNormal;    // farewell_devour_normal — 포식 카드
        public Sprite FarewellDevourSelected;  // farewell_devour_selected
        public Sprite FarewellReturnNormal;    // farewell_return_normal — 귀향 카드
        public Sprite FarewellReturnSelected;  // farewell_return_selected
        public Sprite FarewellPillDevour;      // farewell_pill_devour — '고유 스킬 획득' 알약
        public Sprite FarewellPillReturn;      // farewell_pill_return — '습성 전원 계승' 알약
        public Sprite FarewellPlus;            // farewell_plus — 섹션 머리·아이콘 사이의 +
        public Sprite FarewellWarning;         // farewell_warning — 경고 줄의 !
        public Sprite FarewellConfirm;         // farewell_confirm_normal — 최종 확인(마우스 올림은 코드가 밝게)
        public Sprite FarewellConfirmPressed;  // farewell_confirm_pressed — 최종 확인을 누른 동안
        public Sprite FarewellBlessing;        // Icons/icon_blessing — 귀향 카드의 '축복 1개 추가'

        public bool HasButtonArt => ButtonNormal != null;
    }
}
