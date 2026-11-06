using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>타이틀 씬의 두 화면(타이틀·동물 선택)의 임시 배치를 만든다. 에디터 전용. 자리는 1920×1080 기준이다.
    /// 카드 6장과 '이번 판의 적' 카드는 격자(GridLayoutGroup)에 넣는다 → 꺼진 카드는 빠지고 나머지가 앞으로 당겨진다.
    /// 적 카드는 같은 카드 프리팹을 격자째 절반 크기로 줄여서 쓴다.</summary>
    static class TitleScreenLayout
    {
        public static void Build(Transform canvas, TMP_FontAsset font, GameObject button, GameObject card, SettingsWindow settings,
            MenuData data, ElementPalette palette, AnimalCardData[] animals, InputActionReference confirm, InputActionReference back)
        {
            RectTransform title = UiFactory.Stretch(canvas, "TitleScreen");
            RectTransform select = UiFactory.Stretch(canvas, "AnimalSelectScreen");
            BuildTitle(title, font, button, select.gameObject, settings);
            BuildSelect(select, font, button, card, data, palette, animals, confirm, back, title.gameObject);
            select.gameObject.SetActive(false);
        }

        static void BuildTitle(Transform panel, TMP_FontAsset font, GameObject button, GameObject selectScreen, SettingsWindow settings)
        {
            UiFactory.Label(panel, "GameTitle", "애니웨이", font, 120f, new Vector2(0f, 260f), new Vector2(1200f, 150f), TextAlignmentOptions.Center, UiFactory.Text, true);
            UiFactory.Label(panel, "GameSubtitle", "AniWay", font, 44f, new Vector2(0f, 170f), new Vector2(800f, 60f), TextAlignmentOptions.Center, UiFactory.SubText);
            Vector2 size = UiPrefabBuilder.ButtonSize;
            Button start = UiPrefabBuilder.PlaceButton(button, panel, "StartButton", "게임 시작", new Vector2(0f, 20f), size);
            Button settingsButton = UiPrefabBuilder.PlaceButton(button, panel, "SettingsButton", "설정", new Vector2(0f, -80f), size);
            Button achievements = UiPrefabBuilder.PlaceButton(button, panel, "AchievementsButton", "업적", new Vector2(0f, -180f), size);
            Button quit = UiPrefabBuilder.PlaceButton(button, panel, "QuitButton", "게임 종료", new Vector2(0f, -280f), size);

            // 업적(SFR-041, 선택)은 아직 없다: 회색으로 두고 마우스를 올리면 '준비 중'만 보인다
            achievements.interactable = false;
            var hint = UiFactory.Box(achievements.transform, "Hint", new Vector2(320f, 0f), new Vector2(240f, 60f), UiFactory.Panel);
            hint.raycastTarget = false;
            var hintText = UiFactory.Label(hint.transform, "Text", "준비 중", font, 28f, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, UiFactory.Text);
            UiPrefabBuilder.Fill((RectTransform)hintText.transform);
            hint.gameObject.SetActive(false);
            var hover = new SerializedObject(achievements.gameObject.AddComponent<HoverHint>());
            UiPrefabBuilder.Set(hover, "_hint", hint.gameObject);
            hover.ApplyModifiedPropertiesWithoutUndo();

            var screen = new SerializedObject(panel.gameObject.AddComponent<TitleScreen>());
            UiPrefabBuilder.Set(screen, "_startButton", start);
            UiPrefabBuilder.Set(screen, "_settingsButton", settingsButton);
            UiPrefabBuilder.Set(screen, "_quitButton", quit);
            UiPrefabBuilder.Set(screen, "_selectScreen", selectScreen);
            UiPrefabBuilder.Set(screen, "_settingsWindow", settings);
            screen.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildSelect(Transform panel, TMP_FontAsset font, GameObject button, GameObject card, MenuData data, ElementPalette palette,
            AnimalCardData[] animals, InputActionReference confirm, InputActionReference back, GameObject titleScreen)
        {
            UiFactory.Label(panel, "Heading", "함께 떠날 동물 3마리를 고르세요", font, 44f, new Vector2(0f, 490f), new Vector2(1800f, 56f), TextAlignmentOptions.Center, UiFactory.Text, true);
            UiFactory.Label(panel, "SubHeading", "고른 순서가 번호키 1·2·3이 됩니다", font, 26f, new Vector2(0f, 448f), new Vector2(1800f, 34f), TextAlignmentOptions.Center, UiFactory.SubText);

            Transform cardGrid = Grid(panel, "Cards", new Vector2(-240f, -5f), new Vector2(1360f, 860f), 3, 1f);
            Transform enemyArea = UiFactory.Box(panel, "EnemyArea", new Vector2(700f, -5f), new Vector2(460f, 860f), new Color(0.11f, 0.12f, 0.15f)).transform;
            UiFactory.Label(enemyArea, "EnemyHeading", "이번 판의 적", font, 34f, new Vector2(0f, 395f), new Vector2(440f, 46f), TextAlignmentOptions.Center, UiFactory.Text, true);
            var hint = UiFactory.Label(enemyArea, "EnemyHint", "3마리를 다 고르면 정해진다", font, 22f, new Vector2(0f, 352f), new Vector2(440f, 30f), TextAlignmentOptions.Center, UiFactory.SubText);
            Transform enemyGrid = Grid(enemyArea, "EnemyCards", new Vector2(0f, -60f), new Vector2(900f, 1300f), 2, 0.5f);

            var cards = new AnimalCard[animals.Length];
            var enemyCards = new AnimalCard[animals.Length];
            for (int i = 0; i < animals.Length; i++)
            {
                cards[i] = PlaceCard(card, cardGrid, "Card_" + i);
                enemyCards[i] = PlaceCard(card, enemyGrid, "EnemyCard_" + i);
            }

            Vector2 size = UiPrefabBuilder.ButtonSize;
            Button backButton = UiPrefabBuilder.PlaceButton(button, panel, "BackButton", "타이틀로", new Vector2(-780f, -485f), size);
            Button random = UiPrefabBuilder.PlaceButton(button, panel, "RandomButton", "무작위", new Vector2(-360f, -485f), size);
            Button depart = UiPrefabBuilder.PlaceButton(button, panel, "DepartButton", "출발", new Vector2(700f, -485f), size);

            var screen = new SerializedObject(panel.gameObject.AddComponent<AnimalSelectScreen>());
            UiPrefabBuilder.Set(screen, "_data", data);
            UiPrefabBuilder.Set(screen, "_palette", palette);
            SetArray(screen.FindProperty("_animals"), animals);
            SetArray(screen.FindProperty("_cards"), cards);
            SetArray(screen.FindProperty("_enemyCards"), enemyCards);
            UiPrefabBuilder.Set(screen, "_enemyHint", hint.gameObject);
            UiPrefabBuilder.Set(screen, "_randomButton", random);
            UiPrefabBuilder.Set(screen, "_backButton", backButton);
            UiPrefabBuilder.Set(screen, "_departButton", depart);
            UiPrefabBuilder.Set(screen, "_confirmAction", confirm);
            UiPrefabBuilder.Set(screen, "_backAction", back);
            UiPrefabBuilder.Set(screen, "_titleScreen", titleScreen);
            screen.ApplyModifiedPropertiesWithoutUndo();
        }

        // 카드 크기 칸의 격자. scale을 줄이면 격자 전체가 작게 보인다(카드 안의 배치는 그대로)
        static Transform Grid(Transform parent, string name, Vector2 position, Vector2 size, int columns, float scale)
        {
            RectTransform rect = UiFactory.Rect(parent, name, position, size);
            rect.localScale = Vector3.one * scale;
            var grid = rect.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = UiPrefabBuilder.CardSize;
            grid.spacing = new Vector2(20f, 20f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.childAlignment = TextAnchor.UpperCenter;
            return rect;
        }

        static AnimalCard PlaceCard(GameObject prefab, Transform parent, string name)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            return go.GetComponent<AnimalCard>();
        }

        static void SetArray(SerializedProperty property, Object[] values)
        {
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
