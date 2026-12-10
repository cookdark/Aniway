using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>일시정지 창 프리팹을 만들고(같은 경로에 덮어쓰기) PlayerBase 프리팹에 잇는다. 에디터 전용(메뉴 '게임 안 창 디자인 입히기').
    /// 한 캔버스에 창 두 개: 일시정지(판 + '게임 메뉴' + 버튼 4개)와 게임 오버(같은 판 + '게임 오버' + 버튼 2개). 그 위에 설정 창(프리팹 그대로)을 둔다.
    /// 버튼은 타이틀 버튼 그림을 다시 쓴다.
    /// 자리는 피그마 'ESC 설정창'(560×646 — 판 그림과 같은 크기)에서 잰 값이고 판 가운데가 (0, 0)이다. 판 그림이 없으면 상자로 그린다.</summary>
    static class PauseMenuBuilder
    {
        const string Folder = "Assets/_Aniway/Prefabs/UI";
        public const string MenuPath = Folder + "/PauseMenu.prefab";
        static readonly Vector2 TitleCenter = new Vector2(0f, 178f);      // 판 그림 속 어두운 제목 자리
        const float TitleSize = 36f;
        static readonly float[] ButtonY = { 70f, 4f, -62f, -128f, -194f };        // 피그마 버튼 자리(간격 66)
        static readonly float[] GameOverButtonY = { -17f, -83f };          // 버튼 2개를 제목 아래 남은 공간 가운데(−50)에, 같은 간격(시험값)
        static readonly Vector2 ButtonSize = new Vector2(330f, 58f);      // 타이틀 버튼 그림(467×82)을 같은 비율로 줄임(시험값)
        const float ButtonLabelSize = 30f;
        static readonly Vector2 PanelBox = new Vector2(470f, 540f);       // 판 그림이 없을 때
        static readonly Color TitleGold = new Color(1f, 0.78f, 0.3f);
        // 창 뒤 게임 화면을 덮는 검정(시험값). 선형 색 공간이라 90%가 피그마의 65%와 같은 어둡기(설정·버프 창과 같다)
        static readonly Color Dim = new Color(0f, 0f, 0f, 0.9f);

        public static GameObject Rebuild(MenuSkin skin)
        {
            TMP_FontAsset font = UiAssetBuilder.LoadOrCreateFont();
            Sprite frame = UiAssetBuilder.LoadOrCreateFrame();
            MenuData data = UiAssetBuilder.LoadOrCreateMenuData();
            GameObject button = UiPrefabBuilder.LoadOrCreateButton(font, frame);
            GameObject settingsPrefab = UiPrefabBuilder.LoadOrCreateSettings(data, font);

            // 창은 따로 캔버스를 가져서 어느 씬에든 만들기만 하면 된다. HUD(0)·작별 창(20)·버프 창(500)보다 위, 장면 전환 막(1000)보다 아래
            var root = new GameObject("PauseMenu", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            UiPrefabBuilder.Scaler(root.AddComponent<CanvasScaler>());
            root.AddComponent<GraphicRaycaster>();

            var (window, buttons) = MenuWindow(root.transform, "Window", "게임 메뉴",
                new[] { "Resume", "Settings", "Restart", "Title", "Achievements" }, new[] { "계속하기", "설정", "다시하기", "타이틀로", "업적" }, ButtonY, font, button, skin);
            var (gameOverWindow, gameOverButtons) = MenuWindow(root.transform, "GameOverWindow", "게임 오버",
                new[] { "Restart", "Title" }, new[] { "다시하기", "타이틀로" }, GameOverButtonY, font, button, skin);
            // 설정 창: 시작 화면과 같은 프리팹을 일시정지 창 위(같은 캔버스의 마지막 자식)에. 처음엔 꺼 둔다
            var settings = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, root.transform);
            settings.SetActive(false);

            var menu = new SerializedObject(root.AddComponent<PauseMenu>());
            UiPrefabBuilder.Set(menu, "_data", data);
            UiPrefabBuilder.Set(menu, "_window", window);
            UiPrefabBuilder.Set(menu, "_resume", buttons[0]);
            UiPrefabBuilder.Set(menu, "_settings", buttons[1]);
            UiPrefabBuilder.Set(menu, "_restart", buttons[2]);
            UiPrefabBuilder.Set(menu, "_title", buttons[3]);
            UiPrefabBuilder.Set(menu, "_achievements", buttons[4]);
            UiPrefabBuilder.Set(menu, "_settingsWindow", settings.GetComponent<SettingsWindow>());
            UiPrefabBuilder.Set(menu, "_pauseAction", TitleSceneBuilder.FindAction("Pause"));
            menu.ApplyModifiedPropertiesWithoutUndo();
            var gameOver = new SerializedObject(root.AddComponent<GameOverWindow>());
            UiPrefabBuilder.Set(gameOver, "_data", data);
            UiPrefabBuilder.Set(gameOver, "_window", gameOverWindow);
            UiPrefabBuilder.Set(gameOver, "_restart", gameOverButtons[0]);
            UiPrefabBuilder.Set(gameOver, "_title", gameOverButtons[1]);
            gameOver.ApplyModifiedPropertiesWithoutUndo();
            // 편집 중에 Game 창을 가리지 않게 꺼 둔다(ESC·게임 오버 때 켜진다)
            window.SetActive(false);
            gameOverWindow.SetActive(false);
            EnemyTestPrefabBuilder.EnsureFolder(Folder);
            return EnemyTestPrefabBuilder.Save(root, MenuPath);
        }

        // 창 하나: 화면 전체 검정 90%(뒤를 어둡게 하고 클릭을 막는다) + 판 + 제목 글자(금색, 어두운 외곽선) + 버튼들(위에서부터)
        static (GameObject window, Button[] buttons) MenuWindow(Transform root, string name, string titleText, string[] names, string[] labels,
            float[] buttonY, TMP_FontAsset font, GameObject button, MenuSkin skin)
        {
            Transform window = UiFactory.Stretch(root, name);
            window.gameObject.AddComponent<Image>().color = Dim;
            Transform panel = Panel(window, skin);
            TextMeshProUGUI title = UiFactory.Label(panel, "Title", titleText, font, TitleSize, TitleCenter, new Vector2(300f, 50f), TextAlignmentOptions.Center, TitleGold, true);
            title.fontSharedMaterial = UiAssetBuilder.LoadOrCreateOutlineMaterial(font);
            var buttons = new Button[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                buttons[i] = UiPrefabBuilder.PlaceButton(button, panel, names[i], labels[i], new Vector2(0f, buttonY[i]), ButtonSize);
                TMP_Text label = buttons[i].GetComponentInChildren<TMP_Text>();
                label.fontSize = ButtonLabelSize;
                label.fontStyle = FontStyles.Bold;
            }
            return (window.gameObject, buttons);
        }

        // 판 그림이 있으면 원래 크기(560×646)로 화면 가운데에, 없으면 상자 + 금색 테두리
        static Transform Panel(Transform window, MenuSkin skin)
        {
            Sprite art = skin.PausePanel;
            Image image = SettingsPageLayout.ArtImage(window, "Panel", Vector2.zero, art != null ? TitleScreenLayout.NativeSize(art) : PanelBox, art);
            if (art == null)
            {
                image.color = UiFactory.Panel;
                UiFactory.Frame(image.transform, "Border", UiAssetBuilder.LoadOrCreateFrame(), 0.5f, UiFactory.Highlight);
            }
            return image.transform;
        }

        /// <summary>PlayerBase 프리팹에 PauseMenuHost를 붙이고 창 프리팹을 잇는다. 이미 붙어 있고 이어져 있으면 프리팹 파일을 다시 쓰지 않는다.
        /// 프리팹에 붙이므로 PlayerBase를 쓰는 모든 씬에 저절로 들어간다 → 씬은 고치지 않는다.</summary>
        public static void Connect(GameObject menuPrefab)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerBuffsConnector.PlayerPath);
            try
            {
                bool changed = false;
                var host = root.GetComponent<PauseMenuHost>();
                if (host == null)
                {
                    host = root.AddComponent<PauseMenuHost>();
                    changed = true;
                }
                var so = new SerializedObject(host);
                SerializedProperty prefab = so.FindProperty("_menuPrefab");
                if (prefab.objectReferenceValue == null)
                {
                    prefab.objectReferenceValue = menuPrefab.GetComponent<PauseMenu>();
                    so.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }
                if (!changed) return;
                PrefabUtility.SaveAsPrefabAsset(root, PlayerBuffsConnector.PlayerPath);
                Debug.Log("[일시정지] PlayerBase에 PauseMenuHost를 붙이고 창 프리팹을 이었다: " + PlayerBuffsConnector.PlayerPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
