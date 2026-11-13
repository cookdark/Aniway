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
        // 동물 칸
        static readonly Vector2 BadgeAt = new Vector2(-181.5f, 79.5f);
        static readonly Vector2 PortraitAt = new Vector2(-132f, 3f);
        const float NameLeft = -41f, NameY = 51f;
        static readonly Vector2 HpBarAt = new Vector2(82f, -20f);
        static readonly Vector2 HungerBarAt = new Vector2(82f, -60f);
        static readonly Color BarBack = new Color(0.1f, 0.06f, 0.05f, 0.95f);   // 막대 빈 바탕(그림이 없어 어둡게 칠한다)
        const float BarTextSize = 22f;                                           // 막대 안 숫자(시험값)
        static readonly Color HungerTextDark = new Color(0.16f, 0.08f, 0.02f);   // 포만감 숫자 처음 색(노란 막대 위). 이후 색은 FarewellSlotView가 채움 정도로 바꾼다
        static readonly Color BadgeNumber = new Color(0.25f, 0.13f, 0.05f);
        // 방식 카드
        const float IconSize = 100f;
        static readonly Color DisabledTint = new Color(0.45f, 0.45f, 0.45f, 1f);   // 동물을 고르기 전에는 어둡게
        static readonly Color SmallText = new Color(0.92f, 0.9f, 0.86f);
        /// <summary>동물 칸 하나(버튼). 칸 버튼과 화면 부품(FarewellSlotView)을 돌려준다.</summary>
        public static (Button button, FarewellSlotView view) Slot(Transform parent, string name, Vector2 position, TMP_FontAsset font, MenuSkin skin)
        {
            Vector2 size = Size(skin.FarewellSlotNormal, new Vector2(476f, 308f));
            Button button = Pressable(parent, name, position, size, skin.FarewellSlotNormal);
            Transform t = button.transform;
            GameObject selected = Overlay(t, "SelectedLook", skin.FarewellSlotSelected, size);
            Image badge = SettingsPageLayout.ArtImage(t, "Badge", BadgeAt, Size(skin.FarewellBadge, new Vector2(45f, 45f)), skin.FarewellBadge);
            TMP_Text number = Label(badge.transform, "Number", "1", font, 28f, Vector2.zero, badge.rectTransform.sizeDelta, TextAlignmentOptions.Center, BadgeNumber, true);
            Image portrait = SettingsPageLayout.ArtImage(t, "Portrait", PortraitAt, new Vector2(162f, 144f), null);
            TMP_Text animalName = Label(t, "Name", "동물", font, 40f, new Vector2(NameLeft + 130f, NameY), new Vector2(260f, 56f), TextAlignmentOptions.Left, UiFactory.Text, true);
            animalName.enableAutoSizing = true;
            animalName.fontSizeMin = 28f;
            animalName.fontSizeMax = 40f;
            RectTransform bars = UiFactory.Rect(t, "Bars", Vector2.zero, Vector2.zero);
            var (hpFill, hpText) = Bar(bars, "Hp", HpBarAt, skin.FarewellBarHp, new Color(0.9f, 0.2f, 0.2f), UiFactory.Text, font);   // HP는 시안처럼 흰 글자
            var (hungerFill, hungerText) = Bar(bars, "Hunger", HungerBarAt, skin.FarewellBarHunger, new Color(0.95f, 0.75f, 0.15f), HungerTextDark, font);
            TMP_Text status = Label(t, "Status", "", font, 26f, (HpBarAt + HungerBarAt) / 2f, new Vector2(250f, 40f), TextAlignmentOptions.Center, new Color(1f, 0.55f, 0.5f), true);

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
        public static (Button button, FarewellMethodView view) Method(Transform parent, string name, Vector2 position, bool consume, TMP_FontAsset font, MenuSkin skin)
        {
            Sprite normal = consume ? skin.FarewellDevourNormal : skin.FarewellReturnNormal;
            Sprite picked = consume ? skin.FarewellDevourSelected : skin.FarewellReturnSelected;
            Vector2 size = new Vector2(730f, 357f);
            Button button = Pressable(parent, name, position, size, normal);
            Transform t = button.transform;
            // 선택한 귀향 그림은 투명 여백이 작아 실제 테두리 높이를 맞춥니다.
            Vector2 selectedSize = consume ? size : new Vector2(size.x, size.y * 207f / 217f);
            GameObject selected = Overlay(t, "SelectedLook", picked, selectedSize);
            if (normal == null)
            {
                Label(t, "Title", consume ? "포식" : "귀향", font, 54f, new Vector2(0f, 88f), new Vector2(300f, 70f),
                    TextAlignmentOptions.Center, UiFactory.Text, true);
                Label(t, "Reward", consume ? "포만감 최대 회복" : "축복 1개 추가", font, 20f, new Vector2(155f, -48f),
                    new Vector2(210f, 60f), TextAlignmentOptions.Center, SmallText, true);
            }

            Vector2 iconAt = consume ? new Vector2(-91f, -55f) : new Vector2(-132f, -46f);
            Image icon = SettingsPageLayout.ArtImage(t, "Icon", iconAt, Vector2.one * IconSize, null);
            icon.color = Color.white;   // 그림은 동물을 고르면 들어온다. 그림 없이 만들면 임시 상자 색(어두운 갈색)이 남아 그림까지 어둡게 곱해지므로 흰색으로
            icon.preserveAspect = true;
            TMP_Text iconName = Label(t, "IconName", "", font, 17f, iconAt + new Vector2(0f, -58f), new Vector2(170f, 24f),
                TextAlignmentOptions.Center, SmallText, false);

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
        static (Image fill, TMP_Text text) Bar(Transform parent, string name, Vector2 position, Sprite art, Color fallback, Color textColor, TMP_FontAsset font)
        {
            Vector2 size = Size(art, new Vector2(245f, 34f));
            Image back = UiFactory.Box(parent, name + "Back", position, size, BarBack);
            back.raycastTarget = false;
            Image fill = UiFactory.Box(back.transform, "Fill", Vector2.zero, size, art != null ? Color.white : fallback);
            fill.sprite = art;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.raycastTarget = false;
            TMP_Text text = Label(back.transform, "Text", "80/80", font, BarTextSize, Vector2.zero, size, TextAlignmentOptions.Center, textColor, true);
            text.fontSharedMaterial = UiAssetBuilder.LoadOrCreateOutlineMaterial(font);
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
            TextAlignmentOptions align, Color color, bool bold) =>
            UiFactory.Label(parent, name, text, font, size, position, box, align, color, bold);

        /// <summary>그림이 있으면 받은 크기 × ArtScale, 없으면 임시 상자 크기.</summary>
        public static Vector2 Size(Sprite art, Vector2 box) => art != null ? TitleScreenLayout.NativeSize(art) * ArtScale : box;
    }
}
