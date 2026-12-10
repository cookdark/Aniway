using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>타이틀 씬의 두 화면(타이틀·동물 선택)의 배치를 만든다. 에디터 전용. 자리는 1920×1080 기준(가운데가 0,0)이다.
    /// 타이틀은 피그마 시안(화면_타이틀)에서 잰 자리에 판과 버튼을 놓고, 그림은 MenuSkin에서 읽는다(없으면 임시 상자).
    /// 카드 여섯 장을 3열 2행 격자에 배치한다.</summary>
    static class TitleScreenLayout
    {
        // 시안(화면_타이틀)에서 잰 자리. 받은 판·버튼 그림을 시안 위에서 맞춰 본 값이라, 1080p에서 그림의 왼쪽 위가 정수 픽셀에 온다
        static readonly Vector2 PanelCenter = new Vector2(-483.5f, 11.5f);
        static readonly Vector2 PanelBoxSize = new Vector2(567f, 865f);      // 판 그림이 없을 때 상자 크기
        static readonly Vector2 LogoCenter = new Vector2(-494f, 225f);       // 판 그림이 없을 때 제목 글자 자리
        const float ButtonX = -484.5f;
        const float ButtonGroupY = -140f;     // 시안 버튼 4개 묶음의 가운데(−15.5 ~ −264.5)
        const float ButtonSpacing = 83f;
        static readonly Vector2 ButtonBoxSize = new Vector2(430f, 64f);     // 버튼 그림이 없을 때 크기
        const float ButtonLabelSize = 44f;    // 시안 글자 너비(약 77px)에 맞춘 Pretendard 굵게 크기. 버튼 프리팹(34)은 버프 창 등과 같이 쓰므로 여기서만 바꾼다

        public static void Build(Transform canvas, TMP_FontAsset font, GameObject button, GameObject card, SettingsWindow settings,
            MenuData data, ElementPalette palette, AnimalCardData[] animals, InputActionReference confirm, InputActionReference back, MenuSkin skin)
        {
            RectTransform title = UiFactory.Stretch(canvas, "TitleScreen");
            RectTransform select = UiFactory.Stretch(canvas, "AnimalSelectScreen");
            BuildTitle(title, font, button, select.gameObject, settings, skin);
            BuildSelect(select, font, button, card, data, palette, animals, confirm, back, title.gameObject);
            select.gameObject.SetActive(false);
        }

        /// <summary>타이틀 화면: 왼쪽 판(로고 포함) + 버튼 4개(게임 시작·설정·업적·종료). 다시 입힐 때는 예전 배치만 지우고 다시 만든다
        /// → 화면 오브젝트는 그대로라 다른 화면(동물 선택)이 가리키는 연결이 끊기지 않는다.</summary>
        public static void BuildTitle(Transform panel, TMP_FontAsset font, GameObject button, GameObject selectScreen, SettingsWindow settings, MenuSkin skin)
        {
            for (int i = panel.childCount - 1; i >= 0; i--) Object.DestroyImmediate(panel.GetChild(i).gameObject);
            Panel(panel, font, skin);

            var labels = new[] { ("StartButton", "게임 시작"), ("SettingsButton", "설정"),
                ("AchievementsButton", "업적"), ("QuitButton", "종료") };
            Vector2 size = skin.HasButtonArt ? NativeSize(skin.ButtonNormal) : ButtonBoxSize;
            float top = ButtonGroupY + (labels.Length - 1) * 0.5f * ButtonSpacing;
            var buttons = new Button[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                buttons[i] = UiPrefabBuilder.PlaceButton(button, panel, labels[i].Item1, labels[i].Item2, new Vector2(ButtonX, top - i * ButtonSpacing), size);
                TMP_Text label = buttons[i].GetComponentInChildren<TMP_Text>();
                label.fontSize = ButtonLabelSize;
                label.fontStyle = FontStyles.Bold;
            }

            var screen = new SerializedObject(GetOrAdd<TitleScreen>(panel.gameObject));
            UiPrefabBuilder.Set(screen, "_startButton", buttons[0]);
            UiPrefabBuilder.Set(screen, "_settingsButton", buttons[1]);
            UiPrefabBuilder.Set(screen, "_achievementsButton", buttons[2]);
            UiPrefabBuilder.Set(screen, "_quitButton", buttons[3]);
            UiPrefabBuilder.Set(screen, "_selectScreen", selectScreen);
            UiPrefabBuilder.Set(screen, "_settingsWindow", settings);
            screen.ApplyModifiedPropertiesWithoutUndo();
        }

        // 판 그림이 있으면 그 그림(로고 포함)을 원래 크기로, 없으면 상자 + 제목 글자
        static void Panel(Transform parent, TMP_FontAsset font, MenuSkin skin)
        {
            if (skin.TitlePanel != null)
            {
                Image image = UiFactory.Box(parent, "Panel", PanelCenter, NativeSize(skin.TitlePanel), Color.white);
                image.sprite = skin.TitlePanel;
                image.raycastTarget = false;
                return;
            }
            UiFactory.Box(parent, "Panel", PanelCenter, PanelBoxSize, UiFactory.Panel).raycastTarget = false;
            UiFactory.Label(parent, "GameTitle", "AniWay", font, 96f, LogoCenter, new Vector2(540f, 120f), TextAlignmentOptions.Center, UiFactory.Highlight, true);
        }

        /// <summary>그림 1px = 1920×1080 화면의 1칸(PPU 100, 캔버스 기준 100).</summary>
        public static Vector2 NativeSize(Sprite sprite) => sprite.rect.size * (100f / sprite.pixelsPerUnit);

        static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        static void BuildSelect(Transform panel, TMP_FontAsset font, GameObject button, GameObject card, MenuData data, ElementPalette palette,
            AnimalCardData[] animals, InputActionReference confirm, InputActionReference back, GameObject titleScreen)
        {
            UiFactory.Label(panel, "Heading", "함께 탈출할 동물 셋을 고르세요", font, 52f, new Vector2(0f, 484f),
                new Vector2(1760f, 65f), TextAlignmentOptions.Center, new Color(.94f, .74f, .35f), true);
            var count = UiFactory.Label(panel, "SubHeading", "0 / 3 · 카드를 눌러 선택하세요", font, 28f, new Vector2(0f, 421f),
                new Vector2(1600f, 46f), TextAlignmentOptions.Center, UiFactory.SubText);

            Transform cardGrid = Grid(panel, "Cards", new Vector2(0f, -8f), new Vector2(1380f, 565f), 3, 1.28f, TextAnchor.MiddleCenter);
            var cards = new AnimalCard[animals.Length];
            for (int i = 0; i < animals.Length; i++) cards[i] = PlaceCard(card, cardGrid, "Card_" + i);

            Button backButton = UiPrefabBuilder.PlaceButton(button, panel, "BackButton", "타이틀로(Esc)", new Vector2(465f, -471f), new Vector2(360f, 79f));
            Button random = UiPrefabBuilder.PlaceButton(button, panel, "RandomButton", "무작위", new Vector2(-465f, -471f), new Vector2(360f, 79f));
            Button depart = UiPrefabBuilder.PlaceButton(button, panel, "DepartButton", "출발(Enter)", new Vector2(0f, -471f), new Vector2(530f, 79f));

            var screen = new SerializedObject(panel.gameObject.AddComponent<AnimalSelectScreen>());
            UiPrefabBuilder.Set(screen, "_data", data);
            UiPrefabBuilder.Set(screen, "_palette", palette);
            SetArray(screen.FindProperty("_animals"), InDisplayOrder(animals));
            SetArray(screen.FindProperty("_cards"), cards);
            UiPrefabBuilder.Set(screen, "_selectionCount", count);
            UiPrefabBuilder.Set(screen, "_randomButton", random);
            UiPrefabBuilder.Set(screen, "_backButton", backButton);
            UiPrefabBuilder.Set(screen, "_departButton", depart);
            UiPrefabBuilder.Set(screen, "_confirmAction", confirm);
            UiPrefabBuilder.Set(screen, "_backAction", back);
            UiPrefabBuilder.Set(screen, "_titleScreen", titleScreen);
            screen.ApplyModifiedPropertiesWithoutUndo();
        }

        static AnimalCardData[] InDisplayOrder(AnimalCardData[] animals)
        {
            string[] ids = { "Roadrunner", "Fox", "Cobra", "Turtle", "Rhino", "Platypus" };
            return ids.Select(id => System.Array.Find(animals, card => card.Animal.AnimalId == id)).ToArray();
        }

        static Transform Grid(Transform parent, string name, Vector2 position, Vector2 size, int columns, float scale, TextAnchor alignment)
        {
            RectTransform rect = UiFactory.Rect(parent, name, position, size);
            rect.localScale = Vector3.one * scale;
            var grid = rect.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = UiPrefabBuilder.CardSize;
            grid.spacing = new Vector2(28f, 24f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.childAlignment = alignment;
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
