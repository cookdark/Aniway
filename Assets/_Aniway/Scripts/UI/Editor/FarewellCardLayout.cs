using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>작별 창의 카드 두 종류를 만든다(창 전체는 FarewellPanelBuilder). 에디터 전용.
    /// 동물 칸: 칸 그림 + 고른 테 + 번호 배지 + 동물 그림 + 이름 + HP·포만감 막대(빈 바탕은 어둡게) + 상태 글자.
    /// 방식 카드: 카드 그림 + 고른 테 + 제목 + 알약 + 아이콘·이름 + '+' + 즉시 보상 + 툴팁.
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
        static readonly Vector2 TitleAt = new Vector2(204f, 94f);
        static readonly Vector2 PillAt = new Vector2(209f, 25f);
        const float IconSize = 64f;
        static readonly Color DisabledTint = new Color(0.45f, 0.45f, 0.45f, 1f);   // 동물을 고르기 전에는 어둡게
        static readonly Color SmallText = new Color(0.92f, 0.9f, 0.86f);
        // 툴팁: 동물 칸 그림(어두운 바탕 + 금테)을 9칸 자르기로 늘려 쓴다(시험값)
        static readonly Vector2 TooltipSize = new Vector2(700f, 160f);
        static readonly Vector2 TooltipPadding = new Vector2(44f, 35f);   // 칸 그림의 투명 여백 + 금테 + 모서리 장식 안쪽
        const float TooltipGap = -50f;   // 카드 그림 위쪽·툴팁 그림 아래쪽의 투명 여백만큼 내려서 보이는 테끼리 붙지 않을 만큼만 띄운다(포식 약 11칸·귀향 약 6칸)
        const float TooltipFontMin = 18f, TooltipFontMax = 22f;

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
            Button button = Pressable(parent, name, position, Size(normal, new Vector2(730f, 357f)), normal);
            Transform t = button.transform;
            GameObject selected = Overlay(t, "SelectedLook", picked, Size(picked, new Vector2(730f, 357f)));
            TMP_Text title = Label(t, "Title", consume ? "포식" : "귀향", font, 54f, TitleAt, new Vector2(300f, 70f), TextAlignmentOptions.Center, UiFactory.Text, true);
            title.fontSharedMaterial = UiAssetBuilder.LoadOrCreateOutlineMaterial(font);
            Sprite pillArt = consume ? skin.FarewellPillDevour : skin.FarewellPillReturn;
            Image pill = SettingsPageLayout.ArtImage(t, "Pill", PillAt, Size(pillArt, new Vector2(250f, 50f)), pillArt);
            Label(pill.transform, "Text", consume ? "고유 스킬 획득" : "습성 전원 계승", font, 20f, Vector2.zero, pill.rectTransform.sizeDelta, TextAlignmentOptions.Center, UiFactory.Text, true);

            // 아이콘 줄: 포식 = [스킬 아이콘·이름] + '남은 동물 전원 포만감 최대 회복', 귀향 = [습성 아이콘·이름] + [축복 아이콘·'축복 1개 추가']
            Vector2 iconAt = consume ? new Vector2(122f, -57f) : new Vector2(149.5f, -52f);
            Image icon = SettingsPageLayout.ArtImage(t, "Icon", iconAt, Vector2.one * IconSize, null);
            icon.color = Color.white;   // 그림은 동물을 고르면 들어온다. 그림 없이 만들면 임시 상자 색(어두운 갈색)이 남아 그림까지 어둡게 곱해지므로 흰색으로
            icon.preserveAspect = true;
            TMP_Text iconName = Label(t, "IconName", "", font, 14f, iconAt + new Vector2(0f, -44f), new Vector2(140f, 22f), TextAlignmentOptions.Center, SmallText, false);
            Vector2 plusAt = consume ? new Vector2(182f, -57f) : new Vector2(207.5f, -50f);
            SettingsPageLayout.ArtImage(t, "Plus", plusAt, Size(skin.FarewellPlus, new Vector2(23f, 23f)), skin.FarewellPlus);
            if (consume)
                Label(t, "Reward", "남은 동물 전원\n포만감 최대 회복", font, 18f, new Vector2(204f + 90f, -57f), new Vector2(180f, 50f), TextAlignmentOptions.Left, SmallText, true);
            else
            {
                Vector2 blessingAt = new Vector2(263.5f, -52f);
                Image blessing = SettingsPageLayout.ArtImage(t, "Blessing", blessingAt, Vector2.one * IconSize, skin.FarewellBlessing);
                blessing.preserveAspect = true;
                Label(t, "BlessingName", "축복 1개 추가", font, 14f, blessingAt + new Vector2(0f, -44f), new Vector2(140f, 22f), TextAlignmentOptions.Center, SmallText, false);
            }
            var (tooltip, tooltipText) = Tooltip(t, font, Size(normal, new Vector2(730f, 357f)), skin.FarewellSlotNormal);

            var view = button.gameObject.AddComponent<FarewellMethodView>();
            var so = new SerializedObject(view);
            so.FindProperty("_isConsume").boolValue = consume;
            UiPrefabBuilder.Set(so, "_selectedLook", selected);
            UiPrefabBuilder.Set(so, "_icon", icon);
            UiPrefabBuilder.Set(so, "_iconName", iconName);
            UiPrefabBuilder.Set(so, "_tooltip", tooltip);
            UiPrefabBuilder.Set(so, "_tooltipText", tooltipText);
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

        // 툴팁: 카드 바로 위에 뜨는 판 + 세 줄 글자(+ 초록 · − 빨강). 판은 동물 칸 그림을 9칸 자르기로 늘린다 — 네 모서리 장식은 그대로,
        // 변과 가운데만 늘어난다(경계는 StartArtImporter의 Borders). 모서리는 칸과 같은 1.46배로 그린다. 처음엔 꺼 둔다
        static (GameObject box, TMP_Text text) Tooltip(Transform card, TMP_FontAsset font, Vector2 cardSize, Sprite art)
        {
            Vector2 at = new Vector2(0f, cardSize.y / 2f + TooltipSize.y / 2f + TooltipGap);
            Image box = UiFactory.Box(card, "Tooltip", at, TooltipSize, art != null ? Color.white : new Color(0.13f, 0.08f, 0.09f, 0.98f));
            box.sprite = art;
            box.type = Image.Type.Sliced;
            box.pixelsPerUnitMultiplier = 1f / ArtScale;   // 작을수록 모서리가 크게 그려진다(1 → 그림 그대로, 1/1.46 → 1.46배)
            box.raycastTarget = false;
            // 칸 그림은 아래쪽 투명 여백이 위쪽보다 조금 커서(18 · 14px) 글자를 3칸 올려야 보이는 판의 가운데다
            TMP_Text text = Label(box.transform, "Text", "", font, TooltipFontMax, new Vector2(0f, 3f), TooltipSize - 2f * TooltipPadding, TextAlignmentOptions.Left, UiFactory.Text, false);
            text.enableAutoSizing = true;   // 긴 효과 글이면 18까지만 줄인다(1080p에서 읽히는 크기)
            text.fontSizeMin = TooltipFontMin;
            text.fontSizeMax = TooltipFontMax;
            text.richText = true;
            box.gameObject.SetActive(false);
            return (box.gameObject, text);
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
