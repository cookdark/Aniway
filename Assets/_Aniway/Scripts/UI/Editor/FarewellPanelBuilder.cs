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
        static readonly Vector2 FrameAt = new Vector2(0f, 33f);
        static readonly Vector2 TitleAt = new Vector2(0f, 422f);
        const float AnimalHeaderY = 357f, MethodHeaderY = 23f, HeaderPlusX = -720.5f;
        static readonly float[] SlotX = { -496f, 0f, 496f };
        const float SlotY = 189f;
        static readonly Vector2 ConsumeAt = new Vector2(-382f, -191f);
        static readonly Vector2 ReturnAt = new Vector2(381f, -191f);
        // 경고 줄은 창 아래 테두리의 가운데 홈 안에 둔다. 홈은 아래로 갈수록 좁다(y −360에서 ±230, −390에서 ±190, 창 그림에서 잰 값).
        // 두 줄일 때 아랫줄이 최종 확인 버튼(위 끝 −394)에 닿지 않고, 윗줄이 방식 카드(아래 끝 −341)에 닿지 않는 높이
        static readonly Vector2 WarningAt = new Vector2(0f, -367f);
        const string WarningLine = "작별한 동물은 더 이상 조작할 수 없습니다.";
        const float WarningSize = 20f, WarningSizeMin = 16f;   // 시험값: 줄이 셋 이상 되면 16까지 줄인다
        const float WarningIcon = 23f, WarningGap = 12f;       // ! 아이콘 크기, 아이콘과 글자 사이
        const float WarningHeight = 52f;                       // 두 줄이 들어가는 높이
        static readonly Vector2 ConfirmAt = new Vector2(0f, -431.5f);
        const string CommonLoss = "작별하면 그 동물의 몸·HP·포만감·기본 공격 방식·교대 공격을 잃습니다";   // 명세서 작별 창 상단 한 줄
        const float CommonLossSize = 24f;   // 시험값: 머리 글자(26 굵게)보다 한 단계 작게, 오른쪽 끝 700까지
        const float SectionRight = 700f;    // 머리 줄·안내 줄의 오른쪽 끝(창 금테 안쪽)
        static readonly Color Dim = new Color(0f, 0f, 0f, 0.9f);   // 창 뒤 게임 화면(시험값, 버프·일시정지 창과 같다)
        static readonly Color HeaderText = new Color(0.95f, 0.9f, 0.8f);
        static readonly Color Gold = new Color(0.86f, 0.6f, 0.26f, 0.8f);
        static readonly Color MutedText = new Color(0.8f, 0.72f, 0.62f);
        static readonly Color WarningText = new Color(1f, 0.85f, 0.8f);
        static readonly Color ConfirmText = new Color(0.3f, 0.15f, 0.05f);

        public static GameObject Rebuild(MenuSkin skin, AnimalCardData[] animals)
        {
            TMP_FontAsset font = UiAssetBuilder.LoadOrCreateFont();
            var root = new GameObject("FarewellPanel", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasOrder;
            UiPrefabBuilder.Scaler(root.AddComponent<CanvasScaler>());
            root.AddComponent<GraphicRaycaster>();

            Transform window = UiFactory.Stretch(root.transform, "Window");
            window.gameObject.AddComponent<Image>().color = Dim;   // 뒤 화면을 어둡게 하고 클릭을 막는다
            Image frame = SettingsPageLayout.ArtImage(window, "Frame", FrameAt, FarewellCardLayout.Size(skin.FarewellFrame, new Vector2(1596f, 950f)), skin.FarewellFrame);
            if (skin.FarewellFrame == null) frame.color = UiFactory.Panel;
            TMP_Text title = UiFactory.Label(window, "Title", "작별 - 한 마리와 작별해야 한다", font, 44f, TitleAt, new Vector2(1000f, 60f), TextAlignmentOptions.Center, UiFactory.Text, true);
            title.fontSharedMaterial = UiAssetBuilder.LoadOrCreateOutlineMaterial(font);
            // 안내 줄을 먼저 놓고 실제 글자 너비를 재서, 금색 선이 글자 20칸 앞에서 끝나게 한다(글꼴이 바뀌어도 겹치지 않게)
            TMP_Text loss = UiFactory.Label(window, "CommonLoss", CommonLoss, font, CommonLossSize, new Vector2(SectionRight - 450f, AnimalHeaderY), new Vector2(900f, 36f), TextAlignmentOptions.Right, MutedText);
            float lossLeft = SectionRight - loss.GetPreferredValues(CommonLoss).x;
            Header(window, "AnimalHeader", "작별할 동물", AnimalHeaderY, Mathf.Min(lossLeft - 20f, 40f), font, skin);
            Header(window, "MethodHeader", "작별 방식", MethodHeaderY, SectionRight, font, skin);

            var slotButtons = new Button[SlotX.Length];
            var slotViews = new FarewellSlotView[SlotX.Length];
            for (int i = 0; i < SlotX.Length; i++)
                (slotButtons[i], slotViews[i]) = FarewellCardLayout.Slot(window, "Slot" + (i + 1), new Vector2(SlotX[i], SlotY), font, skin);
            var (consume, consumeView) = FarewellCardLayout.Method(window, "Consume", ConsumeAt, true, font, skin);
            var (homecoming, homecomingView) = FarewellCardLayout.Method(window, "Homecoming", ReturnAt, false, font, skin);
            TMP_Text message = WarningRow(window, font, skin);
            Button confirm = Confirm(window, font, skin);
            var regionArt = System.Array.ConvertAll(new[]
            {
                "farewell_next_region_forest", "farewell_next_region_swamp",
                "farewell_next_region", "farewell_next_region_desert"
            }, name => AssetDatabase.LoadAssetAtPath<Sprite>(MenuSkinLoader.FarewellFolder + name + ".png"));
            var (regionCard, regionBoss, regionTerrain) = NextRegion(window, font, regionArt[0]);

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
            BuffCardLayout.SetArray(panel.FindProperty("_nextRegionArt"), regionArt);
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
            TMP_Text terrain = UiFactory.Label(card.transform, "TerrainHeading", "다음 지형 · 숲", font, 15f, new Vector2(105f, 32f), new Vector2(156f, 20f), TextAlignmentOptions.Center, new Color(0.78f, 0.72f, 0.62f), true);
            TMP_Text boss = UiFactory.Label(card.transform, "BossName", "오염된 불사조", font, 17f, new Vector2(-59f, -20f), new Vector2(104f, 24f), TextAlignmentOptions.Left, new Color(0.94f, 0.89f, 0.8f), true);
            return (card, boss, terrain);
        }

        // 섹션 머리: + 아이콘 · 글자 · ◇ · 금색 선(lineRight까지)
        static void Header(Transform window, string name, string text, float y, float lineRight, TMP_FontAsset font, MenuSkin skin)
        {
            SettingsPageLayout.ArtImage(window, name + "Plus", new Vector2(HeaderPlusX, y), FarewellCardLayout.Size(skin.FarewellPlus, new Vector2(23f, 23f)), skin.FarewellPlus);
            UiFactory.Label(window, name, text, font, 26f, new Vector2(HeaderPlusX + 28f + 100f, y), new Vector2(200f, 36f), TextAlignmentOptions.Left, HeaderText, true);
            UiFactory.Label(window, name + "Diamond", "◇", font, 18f, new Vector2(-522f, y), new Vector2(24f, 24f), TextAlignmentOptions.Center, Gold);
            const float lineLeft = -510f;
            Image line = UiFactory.Box(window, name + "Line", new Vector2((lineLeft + lineRight) / 2f, y - 1f), new Vector2(lineRight - lineLeft, 2f), Gold);
            line.raycastTarget = false;
        }

        // 경고 줄: ! 아이콘 + 글자 칸. 글자는 StageFarewellPanel이 바꾼다(고르기 전 한 줄, 고르면 '여우 · 귀향' 줄이 위에 붙어 두 줄).
        // 글자 칸 너비 = 기본 문장 한 줄의 실제 너비(메뉴가 잰다) → 더 긴 글은 그 너비에서 줄을 바꿔 홈 밖으로 나가지 않는다.
        // 글자는 왼쪽 맞춤이라 아이콘과의 간격(12칸)이 글 길이와 상관없이 같고, 기본 문장일 때 아이콘 + 글자가 화면 가운데에 온다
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
            Vector2 size = FarewellCardLayout.Size(skin.FarewellConfirm, new Vector2(350f, 74f));
            Button button = SettingsPageLayout.ArtButton(window, "Confirm", ConfirmAt, size, skin.FarewellConfirm, "최종 확인", font, 32f);
            button.GetComponentInChildren<TMP_Text>().color = ConfirmText;
            var pressed = new SerializedObject(button.gameObject.AddComponent<PressedArt>());
            UiPrefabBuilder.Set(pressed, "_pressed", skin.FarewellConfirmPressed);
            pressed.ApplyModifiedPropertiesWithoutUndo();
            return button;
        }

        // 프리팹에서 보이는 처음 모습(시안처럼): 큰길달리기새·여우·코브라, 1번과 포식을 고른 상태. 게임에서는 창을 열 때 실제 파티로 바뀐다
        static void ShowSample(FarewellSlotView[] slots, FarewellMethodView consume, FarewellMethodView homecoming, AnimalCardData[] animals)
        {
            string[] ids = { "Roadrunner", "Fox", "Cobra" };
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
