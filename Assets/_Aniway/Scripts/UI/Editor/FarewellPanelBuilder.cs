using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>작별 창 프리팹(Prefabs/UI/FarewellPanel)을 지금 배치·그림으로 만들어 같은 경로에 덮어쓴다. 에디터 전용(메뉴 '게임 안 창 디자인 입히기').
    /// 창: 어두운 바탕 + 창 그림 + 제목 + '작별할 동물'(공통 상실 줄) + 동물 칸 3개 + '작별 방식' + 포식·귀향 카드 + 경고 줄 + 최종 확인.
    /// 동작 코드는 개발 팀원의 StageFarewellPanel 그대로이고, 칸·카드의 모양은 FarewellSlotView·FarewellMethodView가 그린다.
    /// 플레이어 연결(_party·_farewell)은 씬에 놓을 때 '작별 창 새 디자인으로 바꿔 끼우기' 메뉴가 넣는다.
    /// 자리는 피그마 '작별 선택창'(1920×1080)에서 잰 값이다(가운데가 0, 0).</summary>
    static class FarewellPanelBuilder
    {
        const string Folder = "Assets/_Aniway/Prefabs/UI";
        public const string PanelPath = Folder + "/FarewellPanel.prefab";
        const int CanvasOrder = 20;   // 예전 작별 창과 같다: HUD(0) 위, 버프 창(500)·일시정지(600) 아래
        // Figma 134:1188, in the original 1093 × 662.83 coordinate space.
        static readonly Vector2 DesignCenter = new Vector2(546.5f, 331.413f);
        static readonly float[] SlotLeft = { 51.04f, 383.78f, 717.18f };
        static Vector2 At(float x, float y) =>
            new Vector2(x - DesignCenter.x, DesignCenter.y - y) * FarewellCardLayout.ArtScale;
        static readonly Vector2 WarningAt = new Vector2(0f, -367f);
        const string WarningLine = "작별을 완료할 수 없습니다. 동물과 방식을 다시 확인하세요.";
        const float WarningSize = 20f, WarningSizeMin = 16f;   // 시험값: 줄이 셋 이상 되면 16까지 줄인다
        const float WarningIcon = 23f, WarningGap = 12f;       // ! 아이콘 크기, 아이콘과 글자 사이
        const float WarningHeight = 52f;                       // 두 줄이 들어가는 높이
        static readonly Color Dim = new Color(0f, 0f, 0f, 0.9f);   // 창 뒤 게임 화면(시험값, 버프·일시정지 창과 같다)
        static readonly Color WarningText = new Color(1f, 0.85f, 0.8f);
        static readonly Color ConfirmText = new Color32(28, 13, 16, 255);

        public static GameObject Rebuild(MenuSkin skin, AnimalCardData[] animals)
        {
            TMP_FontAsset font = UiAssetBuilder.LoadOrCreateFont();
            var fonts = new FarewellFonts();
            var root = new GameObject("FarewellPanel", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasOrder;
            UiPrefabBuilder.Scaler(root.AddComponent<CanvasScaler>());
            root.AddComponent<GraphicRaycaster>();

            Transform window = UiFactory.Stretch(root.transform, "Window");
            window.gameObject.AddComponent<Image>().color = Dim;   // 뒤 화면을 어둡게 하고 클릭을 막는다
            Image frame = SettingsPageLayout.ArtImage(window, "Frame", At(546.5f, 325.45f),
                new Vector2(1093f, 650.9f) * FarewellCardLayout.ArtScale, skin.FarewellFrame);
            if (skin.FarewellFrame == null) frame.color = UiFactory.Panel;
            DesignArt(window, "Title", "farewell_title", 369.19f, 47.72f, 355f, 34f);
            DesignArt(window, "AnimalHeader", "farewell_animals_divider", 50.37f, 97.44f, 967.73f, 26.51f);
            DesignArt(window, "MethodHeader", "farewell_method_divider", 50.37f, 320.81f, 967.73f, 26.51f);

            var slotButtons = new Button[SlotLeft.Length];
            var slotViews = new FarewellSlotView[SlotLeft.Length];
            for (int i = 0; i < SlotLeft.Length; i++)
                (slotButtons[i], slotViews[i]) = FarewellCardLayout.Slot(window, "Slot" + (i + 1),
                    At(SlotLeft[i] + 162.96f, 220.39f), fonts, skin);
            var (consume, consumeView) = FarewellCardLayout.Method(window, "Consume",
                At(287f, 462.7f), true, fonts, skin);
            var (homecoming, homecomingView) = FarewellCardLayout.Method(window, "Homecoming",
                At(805.5f, 462.7f), false, fonts, skin);
            TMP_Text message = WarningRow(window, font, skin);
            message.transform.parent.gameObject.SetActive(false);
            Button confirm = Confirm(window, fonts.Bold, skin);
            var swamp = AssetDatabase.LoadAssetAtPath<Sprite>(MenuSkinLoader.FarewellFolder + "farewell_next_region_swamp.png");
            var desert = AssetDatabase.LoadAssetAtPath<Sprite>(MenuSkinLoader.FarewellFolder + "farewell_next_region_desert.png");
            var (regionCard, regionBoss, regionTerrain) = NextRegion(window, font, swamp != null ? swamp : desert);

            var panel = new SerializedObject(root.AddComponent<StageFarewellPanel>());
            UiPrefabBuilder.Set(panel, "_panel", window.gameObject);
            BuffCardLayout.SetArray(panel.FindProperty("_animals"), animals);
            BuffCardLayout.SetArray(panel.FindProperty("_cards"), new Object[0]);
            BuffCardLayout.SetArray(panel.FindProperty("_slotViews"), slotViews);
            BuffCardLayout.SetArray(panel.FindProperty("_animalButtons"), slotButtons);
            UiPrefabBuilder.Set(panel, "_consume", consume);
            UiPrefabBuilder.Set(panel, "_homecoming", homecoming);
            UiPrefabBuilder.Set(panel, "_confirm", confirm);
            UiPrefabBuilder.Set(panel, "_message", message);
            UiPrefabBuilder.Set(panel, "_swampPreview", swamp);
            UiPrefabBuilder.Set(panel, "_desertPreview", desert);
            UiPrefabBuilder.Set(panel, "_nextRegionCard", regionCard);
            UiPrefabBuilder.Set(panel, "_nextRegionBoss", regionBoss);
            UiPrefabBuilder.Set(panel, "_nextRegionTerrain", regionTerrain);
            panel.ApplyModifiedPropertiesWithoutUndo();

            ShowSample(slotViews, consumeView, homecomingView, animals);
            window.gameObject.SetActive(false);   // 편집 중에 Game 창을 가리지 않게 꺼 둔다(작별을 고를 때 켜진다)
            EnemyTestPrefabBuilder.EnsureFolder(Folder);
            return EnemyTestPrefabBuilder.Save(root, PanelPath);
        }

        static (Image card, TMP_Text boss, TMP_Text terrain) NextRegion(Transform window, TMP_FontAsset font, Sprite sprite)
        {
            if (sprite == null) return (null, null, null);
            Image card = SettingsPageLayout.ArtImage(window, "NextRegion", new Vector2(-385f, 105f), new Vector2(430f, 166f), sprite);
            HudArt.Anchor(card.rectTransform, HudArt.BottomRight);
            UiFactory.Label(card.transform, "Heading", "다음 지역", font, 20f, new Vector2(-150f, 64f), new Vector2(94f, 24f), TextAlignmentOptions.Left, new Color(0.85f, 0.75f, 0.53f), true);
            UiFactory.Label(card.transform, "BossHeading", "다음 보스", font, 15f, new Vector2(-117f, 32f), new Vector2(136f, 20f), TextAlignmentOptions.Center, new Color(0.78f, 0.72f, 0.62f), true);
            TMP_Text terrain = UiFactory.Label(card.transform, "TerrainHeading", "다음 지형 · 늪", font, 15f, new Vector2(105f, 32f), new Vector2(156f, 20f), TextAlignmentOptions.Center, new Color(0.78f, 0.72f, 0.62f), true);
            TMP_Text boss = UiFactory.Label(card.transform, "BossName", "오염된 악어", font, 17f, new Vector2(-59f, -20f), new Vector2(104f, 24f), TextAlignmentOptions.Left, new Color(0.94f, 0.89f, 0.8f), true);
            return (card, boss, terrain);
        }

        static void DesignArt(Transform window, string name, string file, float x, float y, float width, float height)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(MenuSkinLoader.FarewellFolder + file + ".png");
            SettingsPageLayout.ArtImage(window, name, At(x + width / 2f, y + height / 2f),
                new Vector2(width, height) * FarewellCardLayout.ArtScale, sprite);
        }

        static TMP_Text WarningRow(Transform window, TMP_FontAsset font, MenuSkin skin)
        {
            RectTransform row = UiFactory.Rect(window, "Warning", WarningAt, Vector2.zero);
            TMP_Text text = UiFactory.Label(row, "Text", WarningLine, font, WarningSize, Vector2.zero, new Vector2(1000f, WarningHeight), TextAlignmentOptions.Left, WarningText);
            float width = text.GetPreferredValues(WarningLine).x + 4f;   // 4칸 여유: 반올림 때문에 기본 문장이 두 줄로 넘어가지 않게
            float total = WarningIcon + WarningGap + width;
            row.sizeDelta = new Vector2(total, WarningHeight);
            text.rectTransform.sizeDelta = new Vector2(width, WarningHeight);
            text.rectTransform.anchoredPosition = new Vector2(total / 2f - width / 2f, 0f);
            text.enableAutoSizing = true;   // 보통은 20 그대로, 줄이 셋 이상 되는 긴 글일 때만 줄인다
            text.fontSizeMin = WarningSizeMin;
            text.fontSizeMax = WarningSize;
            SettingsPageLayout.ArtImage(row, "Icon", new Vector2(-total / 2f + WarningIcon / 2f, 0f), Vector2.one * WarningIcon, skin.FarewellWarning);
            return text;
        }

        // 최종 확인: 평소 88%·마우스 올림 100%·누를 수 없으면 어둡게(색 곱하기), 누른 동안은 눌림 그림(PressedArt)
        static Button Confirm(Transform window, TMP_FontAsset font, MenuSkin skin)
        {
            Vector2 size = new Vector2(238.617f, 50.375f) * FarewellCardLayout.ArtScale;
            Button button = SettingsPageLayout.ArtButton(window, "Confirm", At(546.31f, 628.19f),
                size, skin.FarewellConfirm, "최종 확인", font, 19.885f * FarewellCardLayout.ArtScale);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();
            label.color = ConfirmText;
            label.fontStyle = FontStyles.Normal;
            label.fontSharedMaterial = font.material;
            label.rectTransform.anchoredPosition = new Vector2(0.4f, 0.48f) * FarewellCardLayout.ArtScale;
            var pressed = new SerializedObject(button.gameObject.AddComponent<PressedArt>());
            UiPrefabBuilder.Set(pressed, "_pressed", skin.FarewellConfirmPressed);
            pressed.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        // 프리팹에서 보이는 처음 모습(시안처럼): 큰길달리기새·여우·코브라, 1번과 포식을 고른 상태. 게임에서는 창을 열 때 실제 파티로 바뀐다
        static void ShowSample(FarewellSlotView[] slots, FarewellMethodView consume, FarewellMethodView homecoming, AnimalCardData[] animals)
        {
            string[] ids = { "Roadrunner", "Fox", "Turtle" };
            AnimalCardData first = null;
            for (int i = 0; i < slots.Length; i++)
            {
                AnimalCardData card = System.Array.Find(animals, c => c != null && c.Animal != null && c.Animal.AnimalId == ids[i]);
                if (card == null) continue;
                if (i == 0) first = card;
                slots[i].Show(i, new PlayerAnimalState(card.Animal), card, i == 0);
            }
            consume.Show(first, true);
            homecoming.Show(first, false);
        }

        /// <summary>동물 카드 데이터의 빈 아이콘 칸을 Farewell/Icons/skill_동물.png·habit_동물.png로 채운다. 채운 칸 수를 돌려준다.</summary>
        public static int FillAnimalIcons(AnimalCardData[] animals)
        {
            int filled = 0;
            foreach (AnimalCardData card in animals)
            {
                if (card == null || card.Animal == null) continue;
                string id = card.Animal.AnimalId.ToLowerInvariant();
                bool changed = false;
                if (card.SkillIcon == null)
                {
                    card.SkillIcon = AssetDatabase.LoadAssetAtPath<Sprite>($"{MenuSkinLoader.FarewellFolder}Icons/skill_{id}.png");
                    changed |= card.SkillIcon != null;
                }
                if (card.TraitIcon == null)
                {
                    card.TraitIcon = AssetDatabase.LoadAssetAtPath<Sprite>($"{MenuSkinLoader.FarewellFolder}Icons/habit_{id}.png");
                    changed |= card.TraitIcon != null;
                }
                if (!changed) continue;
                EditorUtility.SetDirty(card);
                filled++;
            }
            return filled;
        }
    }
}
