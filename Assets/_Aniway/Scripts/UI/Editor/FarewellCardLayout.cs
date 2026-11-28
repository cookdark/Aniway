using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>작별 창의 카드 두 종류를 만든다(창 전체는 FarewellPanelBuilder). 에디터 전용.
    /// 동물 칸: 칸 그림 + 고른 테 + 번호 배지 + 동물 그림 + 이름 + HP·포만감 막대(빈 바탕은 어둡게) + 상태 글자.
    /// 방식 카드: 제목·공통 보상이 포함된 카드 그림 위에 동물별 아이콘·이름을 올린다.
    /// 자리는 피그마 '작별 선택창'(1920×1080)에서 잰 값이고 카드 가운데가 (0, 0)이다. 그림은 받은 크기의 ArtScale배.</summary>
    static class FarewellCardLayout
    {
        public const float ArtScale = 1.46f;   // 받은 그림 → 시안 크기(시안에서 재면 약 1.48)
        static readonly Vector2 SlotCenter = new Vector2(162.96f, 105.06f);
        static readonly Color BarBack = new Color(0.1f, 0.06f, 0.05f, 0.95f);
        static readonly Color BadgeNumber = new Color32(39, 31, 26, 255);
        static Vector2 Size(float width, float height) => new Vector2(width, height) * ArtScale;
        static Vector2 Center(float x, float y, Vector2 origin) =>
            new Vector2(x - origin.x, origin.y - y) * ArtScale;
        static Vector2 SlotAt(float x, float y) => Center(x, y, SlotCenter);
        static readonly Color DisabledTint = new Color(0.45f, 0.45f, 0.45f, 1f);   // 동물을 고르기 전에는 어둡게
        /// <summary>동물 칸 하나(버튼). 칸 버튼과 화면 부품(FarewellSlotView)을 돌려준다.</summary>
        public static (Button button, FarewellSlotView view) Slot(Transform parent, string name, Vector2 position, FarewellFonts fonts, MenuSkin skin)
        {
            Vector2 size = Size(325.92f, 210.12f);
            Button button = Pressable(parent, name, position, size, skin.FarewellSlotNormal);
            Transform t = button.transform;
            GameObject selected = Overlay(t, "SelectedLook", skin.FarewellSlotSelected, size);
            Image portrait = SettingsPageLayout.ArtImage(t, "Portrait", SlotAt(76.65f, 102.28f),
                Size(113.45f, 123.03f), null);
            portrait.preserveAspect = true;
            Image badge = SettingsPageLayout.ArtImage(t, "Badge", SlotAt(41.10f, 51.71f), Size(30.49f, 30.49f), skin.FarewellBadge);
            TMP_Text number = Label(badge.transform, "Number", "1", fonts.ExtraBold, 21.21f * ArtScale,
                new Vector2(0f, -0.42f) * ArtScale, Size(30.49f, 30.49f), TextAlignmentOptions.Center, BadgeNumber);
            TMP_Text animalName = Label(t, "Name", "동물", fonts.Bold, 24.687f * ArtScale,
                SlotAt(222.88f, 72f), Size(174f, 34f), TextAlignmentOptions.Left, Color.white);
            animalName.enableAutoSizing = true;
            animalName.fontSizeMin = 20f * ArtScale;
            animalName.fontSizeMax = 24.687f * ArtScale;
            RectTransform bars = UiFactory.Rect(t, "Bars", Vector2.zero, Vector2.zero);
            Vector2 hp = SlotAt(218.395f, 118.815f);
            Vector2 hunger = SlotAt(218.395f, 145.275f);
            var (hpFill, hpText) = Bar(bars, "Hp", hp, skin.FarewellBarHp, new Color(0.9f, 0.2f, 0.2f), fonts.SemiBold);
            var (hungerFill, hungerText) = Bar(bars, "Hunger", hunger, skin.FarewellBarHunger, new Color(0.95f, 0.75f, 0.15f), fonts.SemiBold);
            TMP_Text status = Label(t, "Status", "", fonts.Bold, 18f * ArtScale, (hp + hunger) / 2f,
                Size(170f, 25f), TextAlignmentOptions.Center, new Color(1f, 0.55f, 0.5f));

            var view = button.gameObject.AddComponent<FarewellSlotView>();
            var so = new SerializedObject(view);
            UiPrefabBuilder.Set(so, "_selectedLook", selected);
            UiPrefabBuilder.Set(so, "_number", number);
            UiPrefabBuilder.Set(so, "_name", animalName);
            UiPrefabBuilder.Set(so, "_hpText", hpText);
            UiPrefabBuilder.Set(so, "_hungerText", hungerText);
            UiPrefabBuilder.Set(so, "_status", status);
            UiPrefabBuilder.Set(so, "_portrait", portrait);
            UiPrefabBuilder.Set(so, "_hpFill", hpFill);
            UiPrefabBuilder.Set(so, "_hungerFill", hungerFill);
            UiPrefabBuilder.Set(so, "_bars", bars.gameObject);
            so.ApplyModifiedPropertiesWithoutUndo();
            return (button, view);
        }

        /// <summary>방식 카드 하나(버튼). consume이면 포식, 아니면 귀향.</summary>
        public static (Button button, FarewellMethodView view) Method(Transform parent, string name, Vector2 position, bool consume, FarewellFonts fonts, MenuSkin skin)
        {
            Sprite normal = consume ? skin.FarewellDevourNormal : skin.FarewellReturnNormal;
            Sprite picked = consume ? skin.FarewellDevourSelected : skin.FarewellReturnSelected;
            Vector2 size = Size(524f, 255.4f);
            Button button = Pressable(parent, name, position, size, normal);
            button.transition = Selectable.Transition.None;

            Transform t = button.transform;
            GameObject selected = Overlay(t, "SelectedLook", picked, size);
            selected.GetComponent<Image>().raycastTarget = false;
            ((RectTransform)selected.transform).anchoredPosition = Vector2.zero;

            Vector2 cardCenter = new Vector2(consume ? 287f : 805.5f, 462.7f);
            Vector2 ArtAt(float x, float y) => Center(x, y, cardCenter);
            float centerX = consume ? 286.85f : 805.56f;
            Label(t, "Title", consume ? "포식" : "귀향", fonts.MethodHeading, 31.2f * ArtScale,
                ArtAt(centerX, 400.1f), Size(160f, 44.8f), TextAlignmentOptions.Center, Color.white);
            Sprite pillSprite = consume ? skin.FarewellPillDevour : skin.FarewellPillReturn;
            Image pill = SettingsPageLayout.ArtImage(t, "SubtitlePlate", ArtAt(centerX, 435.2f),
                Size(172f, 34.2f), pillSprite);
            pill.raycastTarget = false;
            CanvasGroup badge = pill.gameObject.AddComponent<CanvasGroup>();
            badge.ignoreParentGroups = true;
            badge.blocksRaycasts = false;
            Label(pill.transform, "Subtitle", consume ? "고유 스킬 획득" : "습성 전원 계승", fonts.MethodHeading, 12.7f * ArtScale,
                Vector2.zero, Size(130f, 22f), TextAlignmentOptions.Center, Color.white);

            Vector2 iconAt = consume ? ArtAt(227.46f, 499.77f) : ArtAt(715.61f, 495.25f);
            Image icon = SettingsPageLayout.ArtImage(t, "Icon", iconAt, Size(80.67f, 80.67f), null);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            TMP_Text iconName = Label(t, "IconName", "", fonts.Medium, 8.157f * ArtScale,
                ArtAt(715.61f, 542.27f), Size(105f, 13f), TextAlignmentOptions.Center, Color.white);
            iconName.gameObject.SetActive(!consume);

            Vector2 plusAt = consume ? ArtAt(285.87f, 492.68f) : ArtAt(805.68f, 495.38f);
            float plusSize = consume ? 15.64f : 27.46f;
            Image plus = SettingsPageLayout.ArtImage(t, "Plus", plusAt, Size(plusSize, plusSize), skin.FarewellPlus);
            plus.raycastTarget = false;
            if (consume)
            {
                Label(t, "Reward", "남은 동물 전원\n포만감 최대 회복", fonts.Medium, 15.64f * ArtScale,
                    ArtAt(360.18f, 492.68f), Size(113.42f, 46.93f), TextAlignmentOptions.MidlineLeft, Color.white);
            }
            else
            {
                Image blessing = SettingsPageLayout.ArtImage(t, "Blessing", ArtAt(895.97f, 495.25f),
                    Size(80.67f, 80.67f), skin.FarewellBlessing);
                blessing.preserveAspect = true;
                blessing.raycastTarget = false;
                Label(t, "Reward", "축복 1개 추가", fonts.Medium, 8.157f * ArtScale,
                    ArtAt(894.96f, 542.27f), Size(85f, 13f), TextAlignmentOptions.Center, Color.white);
            }

            var view = button.gameObject.AddComponent<FarewellMethodView>();
            var so = new SerializedObject(view);
            so.FindProperty("_isConsume").boolValue = consume;
            UiPrefabBuilder.Set(so, "_selectedLook", selected);
            UiPrefabBuilder.Set(so, "_icon", icon);
            UiPrefabBuilder.Set(so, "_iconName", iconName);
            so.ApplyModifiedPropertiesWithoutUndo();
            return (button, view);
        }

        // 막대: 어두운 빈 바탕 + 막대 그림(채우기 방식 — fillAmount만큼 왼쪽부터) + 가운데 숫자. 그림이 없으면 색 막대.
        // 숫자는 글자색으로 읽히게 한다: HP는 흰 글자(빨간 막대·빈 바탕 모두에서 읽힘), 포만감은 노란 막대가 밝아 채움 정도에 따라 어둡게·밝게.
        // 외곽선(어두운 갈색)도 넣지만 글꼴 그림의 여백이 작아(6px) 22px 글자에서는 1px이 안 돼 가장자리를 조금 또렷하게 할 뿐이다
        static (Image fill, TMP_Text text) Bar(Transform parent, string name, Vector2 position, Sprite art, Color fallback, TMP_FontAsset font)
        {
            Vector2 size = Size(167.69f, 22.87f);
            Image back = UiFactory.Box(parent, name + "Back", position, size, BarBack);
            back.raycastTarget = false;
            Image fill = UiFactory.Box(back.transform, "Fill", Vector2.zero, size, art != null ? Color.white : fallback);
            fill.sprite = art;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.raycastTarget = false;
            TMP_Text text = Label(back.transform, "Text", "80/80", font, 13.553f * ArtScale,
                Vector2.up * (0.3f * ArtScale), size, TextAlignmentOptions.Center, Color.white);
            return (fill, text);
        }

        // 누를 수 있는 카드: 카드 그림이 바탕(색 곱하기 — 평소 88%, 마우스 올림 100%, 누를 수 없으면 어둡게). MenuButton은 클릭 소리
        static Button Pressable(Transform parent, string name, Vector2 position, Vector2 size, Sprite art)
        {
            Button button = SettingsPageLayout.ArtButton(parent, name, position, size, art, "", null, 0f);
            ColorBlock colors = button.colors;
            colors.disabledColor = DisabledTint;
            button.colors = colors;
            return button;
        }

        // 고른 모양: 밝은 테 그림을 바탕 바로 위(글자 뒤)에 겹친다. 그림이 없으면 노란 테두리
        static GameObject Overlay(Transform card, string name, Sprite art, Vector2 size)
        {
            GameObject look;
            if (art != null) look = SettingsPageLayout.ArtImage(card, name, Vector2.zero, size, art).gameObject;
            else look = UiFactory.Frame(card, name, UiAssetBuilder.LoadOrCreateFrame(), 0.375f, UiFactory.Highlight);
            look.transform.SetSiblingIndex(0);
            look.SetActive(false);
            return look;
        }

        static TMP_Text Label(Transform parent, string name, string text, TMP_FontAsset font, float size, Vector2 position, Vector2 box,
            TextAlignmentOptions align, Color color, bool bold = false) =>
            UiFactory.Label(parent, name, text, font, size, position, box, align, color, bold);

        /// <summary>그림이 있으면 받은 크기 × ArtScale, 없으면 임시 상자 크기.</summary>
        public static Vector2 Size(Sprite art, Vector2 box) => art != null ? TitleScreenLayout.NativeSize(art) * ArtScale : box;
    }
}
