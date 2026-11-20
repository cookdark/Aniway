using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AniWay
{
    static class AchievementUiBuilder
    {
        const string Art = "Assets/_Aniway/UI/Sprites/Achievements";
        const string CatalogPath = "Assets/_Aniway/ScriptableObjects/UI/Resources/AchievementCatalog.asset";
        const string ViewPath = "Assets/_Aniway/Prefabs/UI/Resources/AchievementsUI.prefab";
        static readonly Color Cream = new(1f, .91f, .77f), Muted = new(.85f, .73f, .61f);
        static readonly (AchievementId id, string title, string condition, int goal)[] Entries =
        {
            (AchievementId.FirstEscape, "첫 번째 탈출", "1스테이지 보스를 처치하거나 정화하기", 1),
            (AchievementId.SavedBreath, "구해 준 숨", "잡몹을 처음으로 정화하기", 1),
            (AchievementId.FirstSeed, "첫 번째 씨앗", "보스를 처음으로 정화하여 정화의 씨앗 얻기", 1),
            (AchievementId.Power, "남겨진 힘", "한 판에서 두 번의 작별을 모두 포식으로 선택하기", 1),
            (AchievementId.Heart, "남겨진 마음", "한 판에서 두 번의 작별을 모두 귀향으로 선택하기", 1),
            (AchievementId.CrossedChoice, "엇갈린 선택", "한 판에서 포식과 귀향을 각각 한 번 선택하기", 1),
            (AchievementId.Warmth, "등 뒤의 온기", "귀향 축복으로 동물의 전투 불능을 막기", 1),
            (AchievementId.SixFarewells, "여섯 번의 작별", "여섯 동물을 모두 한 번 이상 작별 대상으로 선택하기", 6),
            (AchievementId.ChangedLand, "변화의 땅", "정화의 씨앗 0개로 ‘새로 지은 집’ 엔딩에 도달하기", 1),
            (AchievementId.SharedHome, "서로의 자리", "정화의 씨앗 1~2개로 ‘함께 사는 집’ 엔딩에 도달하기", 1),
            (AchievementId.RestoredHome, "원래의 숲으로", "정화의 씨앗 3개로 ‘되찾은 집’ 엔딩에 도달하기", 1),
            (AchievementId.ThreeEndings, "세 갈래의 길", "서로 다른 엔딩 3종에 모두 도달하기", 3),
            (AchievementId.PureRoom, "남김없이 구한 방", "전투방 한 곳의 잡몹을 모두 정화하여 클리어하기", 1),
            (AchievementId.PurificationDay, "정화를 선택한 하루", "한 판에서 잡몹을 30마리 이상 정화하기", 30),
            (AchievementId.Unbroken, "끊어지지 않은 여정", "동물의 전투 불능 없이 엔딩에 도달하기", 1),
            (AchievementId.Flawless, "상처 없는 승리", "보스전 한 번을 직접 피격 없이 클리어하기\n보호막으로 막아도 피격으로 셉니다.", 1),
            (AchievementId.FastReturn, "발 빠른 귀향", $"{AchievementCatalog.FastReturnMinutes}분 이내에 엔딩에 도달하기", 1),
            (AchievementId.FoxLeap, "불꽃이 닿는 곳", "여우불 도약 한 번으로 적 3마리 이상 적중시키기", 1),
            (AchievementId.RhinoSlam, "대지의 울림", "대지 돌진의 내려찍기 한 번으로 적 3마리 이상 적중시키기", 1),
            (AchievementId.WindGather, "휘몰아치는 바람", "돌풍 모으기 한 번으로 잡몹 4마리 이상 끌어모으기", 1),
            (AchievementId.DetectionPulse, "예고된 빈틈", "감지 파동 한 번으로 잡몹 2마리 이상의 공격 예고를 취소하기", 1),
            (AchievementId.Venom, "퍼져 가는 맹독", "껍질에 숨은 거북이에게 중독 5중첩 적용하기", 1),
        };

        [MenuItem("AniWay/업적 화면 만들기")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            ImportSprites();
            BuildCatalog();
            BuildView();
            ConnectMenus();
            Debug.Log("ANIWAY_ACHIEVEMENT_BUILD_OK");
        }

        static void ImportSprites()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.spritePixelsPerUnit = 100f;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                string name = Path.GetFileNameWithoutExtension(path);
                importer.spriteBorder = name switch
                {
                    "01_MainWindow_Frame" => new Vector4(80,80,80,80),
                    "02_Header_Plaque" => new Vector4(36,28,36,28),
                    "03_List_ScrollContainer" => new Vector4(64,54,64,54),
                    "04_Detail_Panel" => new Vector4(58,54,58,54),
                    "05_Section_Label" => new Vector4(32,22,32,22),
                    _ when path.Contains("/Parts/") && (name.StartsWith("06_") || name.StartsWith("07_") || name.StartsWith("08_"))
                        => new Vector4(30,28,30,28),
                    "12_Description_Box" => Vector4.one * 20,
                    _ => Vector4.zero,
                };
                importer.SaveAndReimport();
            }
        }

        static void BuildCatalog()
        {
            EnemyTestPrefabBuilder.EnsureFolder(Path.GetDirectoryName(CatalogPath).Replace('\\','/'));
            var catalog = AssetDatabase.LoadAssetAtPath<AchievementCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<AchievementCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            var colors = IconPaths("Color");
            var locked = IconPaths("Monochrome");
            catalog.Entries = Entries.Select(entry => new AchievementCatalog.Entry
            {
                Id = entry.id, Title = entry.title, Condition = entry.condition, Goal = entry.goal,
                ColorIcon = LoadIcon(colors, entry.id), LockedIcon = LoadIcon(locked, entry.id)
            }).ToArray();
            catalog.TurtleEnemy = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Aniway/ScriptableObjects/Enemies/Enemy_Turtle.asset");
            if (catalog.TurtleEnemy == null || catalog.Entries.Any(e => e.ColorIcon == null || e.LockedIcon == null))
                throw new InvalidOperationException("업적 아이콘과 거북이 데이터를 확인해 주세요.");
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }

        static string[] IconPaths(string folder) => AssetDatabase.FindAssets("t:Sprite", new[] { Art + "/" + folder })
            .Select(AssetDatabase.GUIDToAssetPath).Distinct().ToArray();

        // 아이콘 파일의 번호는 저장용 업적 ID와 같습니다.
        static Sprite LoadIcon(string[] paths, AchievementId id)
        {
            string prefix = $"{(int)id:00}_";
            string path = Array.Find(paths, candidate => Path.GetFileName(candidate).StartsWith(prefix, StringComparison.Ordinal));
            return path == null ? null : AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void BuildView()
        {
            var font = UiAssetBuilder.LoadOrCreateFont();
            var root = new GameObject("AchievementsUI", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 850;
            UiPrefabBuilder.Scaler(root.AddComponent<CanvasScaler>());
            root.AddComponent<GraphicRaycaster>();

            var window = UiFactory.Stretch(root.transform, "AchievementWindow");
            window.gameObject.AddComponent<Image>().color = new Color(0,0,0,.86f);
            var panel = ArtBox(window, "Frame", "01_MainWindow_Frame", 0, 20, 1700, 930).transform;
            var header = ArtBox(panel, "Heading", "02_Header_Plaque", 0, 430, 460, 102).transform;
            Label(header, font, "업적", 0, 0, 360, 65, 43);
            var list = ArtBox(panel, "List", "03_List_ScrollContainer", -365, -10, 870, 690).transform;
            var detail = ArtBox(panel, "Details", "04_Detail_Panel", 360, -10, 540, 690).transform;
            Section(list, font, "업적 목록", -250);
            Section(detail, font, "업적 정보", -130);

            var scroll = Scroll(list);
            var row = Row(scroll.content, font);
            var iconSlot = ArtBox(detail, "IconFrame", "09_Empty_IconSlot", -152, 202, 125, 125).transform;
            var detailIcon = Picture(iconSlot, "SelectedIcon", null, 0, 0, 95, 95);
            var detailTitle = Label(detail, font, "", 71, 202, 288, 80, 34);
            var desc = ArtBox(detail, "ConditionFrame", "12_Description_Box", 0, 30, 462, 176).transform;
            var detailCondition = Label(desc, font, "", 0, 0, 417, 145, 25, true);
            var progress = UiFactory.Rect(detail, "Progress", new Vector2(0,-135), new Vector2(462,100));
            var progressText = Label(progress, font, "", 0, 26, 456, 37, 24, true);
            ArtBox(progress, "ProgressFrame", "14_Progress_Frame", 0, -16, 460, 40);
            var progressFill = ArtBox(progress, "ProgressFill", "15_Progress_Fill", 0, -16, 434, 23);
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            var footer = ArtBox(detail, "Status", "13_Status_Footer", 0, -258, 462, 84).transform;
            var detailStatus = Label(footer, font, "", -56, 0, 312, 58, 26, true);
            var statusBadge = ArtBox(footer, "Badge", "10_Status_Plate_Empty", 132, 0, 140, 50);
            var close = Click(ArtBox(panel, "Close", "22_Close_Button", 797, 414, 55, 55));
            var confirm = Click(ArtBox(panel, "Confirm", "24_Confirm_Button_Empty", 0, -437, 285, 78));
            Label(confirm.transform, font, "확인", 0, 0, 250, 62, 34);

            var toast = ArtBox(root.transform, "AchievementToast", "30_Toast_Panel_Assembled_Completed", 0, -91, 740, 135);
            toast.rectTransform.anchorMin = toast.rectTransform.anchorMax = new Vector2(.5f, 1f);
            var toastIcon = Picture(toast.transform, "Icon", null, -291, 0, 58, 58);
            Label(toast.transform, font, "업적 달성!", 0, 23, 375, 36, 29);
            var toastName = Label(toast.transform, font, "", 0, -21, 370, 39, 25);

            var ui = new SerializedObject(root.AddComponent<AchievementUi>());
            Set(ui, ("_window",window.gameObject),("_toast",toast.gameObject),("_progress",progress.gameObject),
                ("_close",close),("_confirm",confirm),("_scroll",scroll),("_row",row),("_detailIcon",detailIcon),
                ("_detailTitle",detailTitle),("_detailCondition",detailCondition),("_detailStatus",detailStatus),
                ("_statusBadge",statusBadge),("_lockedBadge",Part("10_Status_Plate_Empty")),("_completedBadge",Part("11_Status_Plate_Completed")),
                ("_progressText",progressText),("_progressFill",progressFill),("_toastIcon",toastIcon),("_toastName",toastName));
            window.gameObject.SetActive(false);
            toast.gameObject.SetActive(false);
            EnemyTestPrefabBuilder.EnsureFolder(Path.GetDirectoryName(ViewPath).Replace('\\','/'));
            PrefabUtility.SaveAsPrefabAsset(root, ViewPath);
            Object.DestroyImmediate(root);
        }

        static ScrollRect Scroll(Transform parent)
        {
            var scroll = UiFactory.Rect(parent, "Scroll", new Vector2(0,-15), new Vector2(810,580)).gameObject.AddComponent<ScrollRect>();
            var view = UiFactory.Rect(scroll.transform, "Viewport", new Vector2(-22,0), new Vector2(762,580));
            view.gameObject.AddComponent<Image>().color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            var content = UiFactory.Rect(view, "Rows", Vector2.zero, Vector2.zero);
            content.anchorMin = new Vector2(0,1);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f,1);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var track = ArtBox(scroll.transform, "Scrollbar", "16_Scrollbar_Track", 382, 0, 24, 574);
            var slidingArea = UiFactory.Stretch(track.transform, "SlidingArea");
            var handle = ArtBox(slidingArea, "Handle", "17_Scrollbar_Handle", 0, 0, 20, 100);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            track.raycastTarget = handle.raycastTarget = true;
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 50;
            scroll.verticalScrollbar = bar;
            return scroll;
        }

        static AchievementRow Row(Transform parent, TMP_FontAsset font)
        {
            var bg = ArtBox(parent, "Row", "06_Achievement_Row_Default", 0, 0, 760, 84);
            var button = Click(bg);
            var frame = ArtBox(bg.transform, "IconFrame", "09_Empty_IconSlot", -324, 0, 67, 67);
            var icon = Picture(frame.transform, "Icon", null, 0, 0, 56, 56);
            var title = Label(bg.transform, font, "", -50, 17, 455, 33, 27, true);
            var condition = Label(bg.transform, font, "", -50, -17, 455, 29, 20, true);
            condition.color = Muted;
            condition.textWrappingMode = TextWrappingModes.NoWrap;
            condition.overflowMode = TextOverflowModes.Ellipsis;
            var badge = ArtBox(bg.transform, "Status", "10_Status_Plate_Empty", 292, 0, 118, 42);
            var row = bg.gameObject.AddComponent<AchievementRow>();
            var fields = new SerializedObject(row);
            Set(fields, ("_button",button),("_background",bg),("_icon",icon),("_status",badge),
                ("_title",title),("_condition",condition),("_normal",bg.sprite),("_selected",Part("07_Achievement_Row_Selected")),
                ("_completed",Part("08_Achievement_Row_Completed")),("_lockedBadge",badge.sprite),("_completedBadge",Part("11_Status_Plate_Completed")));
            row.gameObject.SetActive(false);
            return row;
        }

        static void Section(Transform parent, TMP_FontAsset font, string text, float x)
        {
            var art = ArtBox(parent, text, "05_Section_Label", x, 326, 247, 56);
            Label(art.transform, font, text, 0, 0, 220, 45, 26);
        }

        static TextMeshProUGUI Label(Transform parent, TMP_FontAsset font, string text,
            float x, float y, float w, float h, float size, bool left = false) =>
            UiFactory.Label(parent, text.Length > 0 ? text : "Text", text, font, size, new Vector2(x,y), new Vector2(w,h),
                left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center, Cream, !left);

        static Sprite Part(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/Parts/{name}.png")
            ?? throw new InvalidOperationException(name);
        static Image ArtBox(Transform parent, string name, string part, float x, float y, float w, float h) =>
            Picture(parent, name, Part(part), x, y, w, h);

        static Image Picture(Transform parent, string name, Sprite sprite, float x, float y, float w, float h)
        {
            var image = UiFactory.Box(parent, name, new Vector2(x,y), new Vector2(w,h), Color.white);
            image.sprite = sprite;
            bool sliced = sprite != null && sprite.border != Vector4.zero;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = !sliced;
            image.raycastTarget = false;
            return image;
        }

        static Button Click(Image image)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f,.92f,.72f);
            button.colors = colors;
            return button;
        }

        static void Set(SerializedObject so, params (string name, Object value)[] values)
        {
            foreach (var (name, value) in values) UiPrefabBuilder.Set(so, name, value);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ConnectMenus()
        {
            var template = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabBuilder.ButtonPath);
            var scene = EditorSceneManager.OpenScene(TitleSceneBuilder.ScenePath);
            var title = Object.FindFirstObjectByType<TitleScreen>();
            var fields = new SerializedObject(title);
            var start = MenuButton(fields,"_startButton");
            var settings = MenuButton(fields,"_settingsButton");
            var quit = MenuButton(fields,"_quitButton");
            const float center = -140f, gap = 83f;
            Move(start, center+1.5f*gap);
            Move(settings, center+.5f*gap);
            Move(quit, center-1.5f*gap);
            AddMenuButton(fields, "_achievementsButton", "AchievementsButton", template, quit, center-.5f*gap);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(TitleSceneBuilder.ScenePath);

            var root = PrefabUtility.LoadPrefabContents(PauseMenuBuilder.MenuPath);
            try
            {
                fields = new SerializedObject(root.GetComponent<PauseMenu>());
                AddMenuButton(fields, "_achievements", "Achievements", template, MenuButton(fields, "_title"), -194f);
                PrefabUtility.SaveAsPrefabAsset(root, PauseMenuBuilder.MenuPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static RectTransform MenuButton(SerializedObject fields, string name) => (RectTransform)
            ((Button)fields.FindProperty(name).objectReferenceValue).transform;

        static void Move(RectTransform button, float y) => button.anchoredPosition = new Vector2(button.anchoredPosition.x, y);

        static void AddMenuButton(SerializedObject fields, string field, string name, GameObject template, RectTransform sibling, float y)
        {
            if (fields.FindProperty(field).objectReferenceValue != null) return;
            var button = UiPrefabBuilder.PlaceButton(template, sibling.parent, name, "업적",
                new Vector2(sibling.anchoredPosition.x,y), sibling.sizeDelta);
            button.transform.SetSiblingIndex(sibling.GetSiblingIndex());
            var label = button.GetComponentInChildren<TMP_Text>();
            label.fontSize = sibling.GetComponentInChildren<TMP_Text>().fontSize;
            label.fontStyle = FontStyles.Bold;
            Set(fields, (field,button));
        }
    }
}
