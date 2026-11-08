using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → 시작 화면 디자인 입히기'(에디터 전용). 그림이 온 만큼 입히고, 없는 것은 임시 상자로 둔다. 다시 눌러도 같은 결과다.
    /// ① 버튼 세 모양(button_normal·hover·pressed)의 크기가 다르면 가장 큰 크기로 가운데 맞춰 투명 여백을 붙인다
    /// → ② MenuSkin의 빈 칸을 UI/Sprites/Start 폴더의 같은 이름 그림으로 채운다(MenuSkinLoader, Inspector에서 넣은 그림은 그대로)
    /// → ③ 버튼 프리팹(MenuButton — 타이틀·버프 창이 같이 쓴다)을 그림 바꾸기 방식으로
    /// → ④ 카드 데이터의 빈 칸(카드용 동물 그림·기본공격 줄)을 채우고 카드 프리팹을 지금 배치로 다시 만든다
    /// → ⑤ 설정 창 프리팹을 지금 배치·그림으로 다시 만든다
    /// → ⑥ Title 씬의 배경·타이틀 화면을 다시 입히고, 동물 선택 화면은 어둡게 덮는 판·격자 칸 크기·'이번 판의 적' 판(카드 틀 늘리기)을 맞춘다.
    /// 처음에 TMP 공용 설정의 한국어 줄바꿈을 띄어쓰기 단위로 켠다(꺼져 있을 때만).</summary>
    static class StartScreenSkinner
    {
        const string Title = "시작 화면 디자인 입히기";
        static readonly string[] ButtonFiles = { "button_normal", "button_hover", "button_pressed" };
        static readonly Color EmptyBackground = new Color(0.07f, 0.08f, 0.11f);
        static readonly Color SelectDim = new Color(0f, 0f, 0f, 0.55f);   // 동물 선택 화면: 배경 위 글자가 읽히게(시험값)

        [MenuItem("AniWay/" + Title)]
        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "플레이를 멈춘 뒤에 다시 눌러 주세요.", "확인");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                if (!File.Exists(TitleSceneBuilder.ScenePath)) throw new System.InvalidOperationException("타이틀 씬이 없다. AniWay → 타이틀 화면 만들기를 먼저 누른다");
                UseKoreanWordWrap();
                EqualizeButtons();
                MakeCardHover();
                MenuSkin skin = MenuSkinLoader.LoadOrCreate();
                ApplyButtonPrefab(skin);
                ApplyCards(skin);
                UiPrefabBuilder.RebuildSettings(UiAssetBuilder.LoadOrCreateMenuData(), UiAssetBuilder.LoadOrCreateFont(), skin);
                Debug.Log($"[{Title}] 설정 창 프리팹을 다시 만듦(창 {Has(skin.SettingsWindow)}, 내용 {Has(skin.ContentSound)}/{Has(skin.ContentScreen)}/{Has(skin.ContentKeys)})");
                ApplyTitleScene(skin);
                Debug.Log($"[{Title}] 완료 — 배경 {Has(skin.TitleBackground)} · 판 {Has(skin.TitlePanel)} · 버튼 {Has(skin.ButtonNormal)}/{Has(skin.ButtonHover)}/{Has(skin.ButtonPressed)}", skin);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "입히지 못했습니다: " + e.Message, "확인");
            }
        }

        static string Has(Sprite sprite) => sprite != null ? sprite.name : "없음(상자)";

        // 한국어 줄바꿈을 띄어쓰기 단위로: TMP 공용 설정(Project Settings → TextMesh Pro → Settings)의 'Use Modern Hangul Line Breaking Rules'.
        // 꺼져 있으면 한글을 글자 사이 아무 데서나 끊는다('작|은'). 프로젝트의 모든 TMP 글자에 적용된다
        static void UseKoreanWordWrap()
        {
            if (TMP_Settings.instance == null || TMP_Settings.useModernHangulLineBreakingRules) return;
            TMP_Settings.useModernHangulLineBreakingRules = true;
            EditorUtility.SetDirty(TMP_Settings.instance);
            AssetDatabase.SaveAssetIfDirty(TMP_Settings.instance);
            Debug.Log($"[{Title}] TMP Settings: 한국어 줄바꿈을 띄어쓰기 단위로 켬(Use Modern Hangul Line Breaking Rules)");
        }

        // 버튼 세 모양의 크기가 다르면 가장 큰 너비·높이로 가운데 맞춰 투명 여백을 붙인다 → 모양이 바뀔 때 버튼이 움직이지 않는다
        static void EqualizeButtons()
        {
            string[] paths = ButtonFiles.Select(f => $"{StartArtImporter.Folder}{f}.png").Where(File.Exists).ToArray();
            if (paths.Length < 2) return;
            Texture2D[] textures = paths.Select(Load).ToArray();
            try
            {
                int width = textures.Max(t => t.width), height = textures.Max(t => t.height);
                for (int i = 0; i < paths.Length; i++)
                {
                    Texture2D t = textures[i];
                    if (t.width == width && t.height == height) continue;
                    var padded = new Texture2D(width, height, TextureFormat.RGBA32, false);
                    padded.SetPixels32(new Color32[width * height]);   // 모두 투명
                    padded.SetPixels32((width - t.width) / 2, (height - t.height) / 2, t.width, t.height, t.GetPixels32());
                    File.WriteAllBytes(paths[i], padded.EncodeToPNG());
                    Object.DestroyImmediate(padded);
                    AssetDatabase.ImportAsset(paths[i]);
                    Debug.Log($"[{Title}] {Path.GetFileName(paths[i])}: {t.width}×{t.height} → {width}×{height} (가운데 맞춤)");
                }
            }
            finally
            {
                foreach (Texture2D t in textures) Object.DestroyImmediate(t);
            }
        }

        // 마우스 올림 덮개: card_normal과 같은 모양(알파 그대로)의 흰 그림. card_normal이 바뀌었을 때만 다시 만든다
        static void MakeCardHover()
        {
            string source = $"{StartArtImporter.Folder}card_normal.png", target = $"{StartArtImporter.Folder}card_hover.png";
            if (!File.Exists(source)) return;
            if (File.Exists(target) && File.GetLastWriteTimeUtc(target) >= File.GetLastWriteTimeUtc(source)) return;
            Texture2D texture = Load(source);
            try
            {
                Color32[] pixels = texture.GetPixels32();
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, pixels[i].a);
                texture.SetPixels32(pixels);
                File.WriteAllBytes(target, texture.EncodeToPNG());
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
            AssetDatabase.ImportAsset(target);
            Debug.Log($"[{Title}] card_hover.png를 card_normal 모양으로 만듦(마우스 올림 덮개)");
        }

        static Texture2D Load(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.LoadImage(File.ReadAllBytes(path));
            return texture;
        }

        // 그림이 있으면 그림 바꾸기(평소·올림·누름). 선택됨 모양은 비워서 평소 그림 → 클릭한 뒤 마우스를 치우면 평소 모양으로 돌아온다
        static void ApplyButtonPrefab(MenuSkin skin)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(UiPrefabBuilder.ButtonPath);
            try
            {
                var image = root.GetComponent<Image>();
                var button = root.GetComponent<Button>();
                var menu = new SerializedObject(root.GetComponent<MenuButton>());
                Transform border = root.transform.Find("HoverBorder");
                bool art = skin.HasButtonArt;
                image.sprite = art ? skin.ButtonNormal : null;
                image.color = art ? Color.white : UiFactory.ButtonFace;
                bool sliced = art && skin.ButtonNormal.border != Vector4.zero;   // 그림에 9칸 경계를 넣었으면 늘려도 양끝이 그대로
                image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
                image.preserveAspect = art && !sliced;                            // 아니면 비율을 지켜 찌그러지지 않게
                button.transition = art ? Selectable.Transition.SpriteSwap : Selectable.Transition.ColorTint;
                button.spriteState = art ? new SpriteState { highlightedSprite = skin.ButtonHover, pressedSprite = skin.ButtonPressed } : new SpriteState();
                // 그림 버튼은 빛나는 그림이 마우스 올림 표시라서 노란 테두리를 쓰지 않는다
                menu.FindProperty("_hoverBorder").objectReferenceValue = !art && border != null ? border.gameObject : null;
                menu.ApplyModifiedPropertiesWithoutUndo();
                if (border != null) border.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, UiPrefabBuilder.ButtonPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void ApplyTitleScene(MenuSkin skin)
        {
            Scene scene = EditorSceneManager.OpenScene(TitleSceneBuilder.ScenePath, OpenSceneMode.Single);
            GameObject canvas = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Canvas");
            if (canvas == null) throw new System.InvalidOperationException("Title 씬에 Canvas가 없다");
            Transform background = canvas.transform.Find("Background");
            Transform title = canvas.transform.Find("TitleScreen");
            Transform select = canvas.transform.Find("AnimalSelectScreen");
            SettingsWindow settings = canvas.GetComponentInChildren<SettingsWindow>(true);
            if (background == null || title == null || select == null || settings == null)
                throw new System.InvalidOperationException("Title 씬의 Canvas 아래 Background·TitleScreen·AnimalSelectScreen·SettingsWindow를 찾지 못했다");

            // 설정 창: 프리팹을 다시 만들었으니 예전 칸(막대 등)에 남은 씬 덮어쓰기를 지우고, 꺼진 채로 두 화면 위에 둔다
            PrefabUtility.RemoveUnusedOverrides(new[] { settings.gameObject }, InteractionMode.AutomatedAction);
            settings.gameObject.SetActive(false);
            settings.transform.SetAsLastSibling();
            ApplyBackground(background.GetComponent<Image>(), skin);
            var button = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabBuilder.ButtonPath);
            TitleScreenLayout.BuildTitle(title, UiAssetBuilder.LoadOrCreateFont(), button, select.gameObject, settings, skin);
            ApplySelectScreen(select, skin);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Title 씬을 저장하지 못했다");
        }

        // 카드: 데이터의 빈 칸(카드용 그림 portrait_동물.png·기본공격 줄·속성 아이콘)을 채우고, 카드 프리팹을 지금 배치로 다시 만든다
        static void ApplyCards(MenuSkin skin)
        {
            AnimalCardData[] cards = UiAssetBuilder.LoadOrCreateCards();
            int portraits = 0;
            foreach (AnimalCardData card in cards)
            {
                if (card == null || card.Portrait != null || card.Animal == null) continue;
                string path = $"{StartArtImporter.PortraitFolder}portrait_{card.Animal.AnimalId.ToLowerInvariant()}.png";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;
                card.Portrait = sprite;
                EditorUtility.SetDirty(card);
                portraits++;
            }
            int lines = UiAssetBuilder.FillMissingBasicLines(cards);
            int icons = FillElementIcons();
            AssetDatabase.SaveAssets();
            UiPrefabBuilder.RebuildCard(UiAssetBuilder.LoadOrCreateFont(), UiAssetBuilder.LoadOrCreateFrame(), skin);
            Debug.Log($"[{Title}] 카드: 그림 {portraits}장 · 기본공격 줄 {lines}개 · 속성 아이콘 {icons}개를 빈 칸에 채움, 카드 프리팹을 다시 만듦(카드 그림 {Has(skin.CardNormal)}/{Has(skin.CardSelected)}, 배지 {Has(skin.CardBadge)})");
        }

        // 속성 아이콘: ElementPalette의 빈 칸을 Icons/element_속성.png(영어, 소문자)로 채운다
        static int FillElementIcons()
        {
            ElementPalette palette = UiAssetBuilder.LoadOrCreatePalette();
            int filled = 0;
            foreach (ElementPalette.Entry entry in palette.Entries)
            {
                if (entry.Icon != null) continue;
                string path = $"{StartArtImporter.Folder}Icons/element_{entry.Element.ToString().ToLowerInvariant()}.png";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;
                entry.Icon = sprite;
                filled++;
            }
            if (filled > 0) EditorUtility.SetDirty(palette);
            return filled;
        }

        // 동물 선택 화면: 배경이 비치되 글자가 읽히게 어두운 판을 맨 뒤에 깔고, 격자 칸을 새 카드 크기로
        static void ApplySelectScreen(Transform select, MenuSkin skin)
        {
            Transform dim = select.Find("Dim");
            if (dim == null)
            {
                dim = UiFactory.Stretch(select, "Dim");
                dim.gameObject.AddComponent<Image>();
            }
            dim.SetSiblingIndex(0);
            var image = dim.GetComponent<Image>();
            image.color = SelectDim;
            image.raycastTarget = false;
            foreach (GridLayoutGroup grid in select.GetComponentsInChildren<GridLayoutGroup>(true))
            {
                grid.cellSize = UiPrefabBuilder.CardSize;
                if (grid.name == "Cards") grid.childAlignment = TextAnchor.MiddleCenter;   // 낮아진 가로 카드 2줄을 칸 가운데에
                if (grid.name == "EnemyCards") TitleScreenLayout.ArrangeEnemyGrid((RectTransform)grid.transform);   // 적 카드 묶음을 판 세로 가운데에
            }
            Transform enemyArea = select.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "EnemyArea");
            if (enemyArea != null) ApplyEnemyPanel(enemyArea.GetComponent<Image>(), skin.CardNormal);
        }

        // '이번 판의 적' 판: 카드 틀(card_normal)을 9칸 자르기로 늘려 쓴다 → 네 모서리 장식은 그대로, 변·가운데만 늘어난다.
        // 모서리는 카드에서 보이는 크기와 같게: 카드는 그림(547)을 440으로 줄여 쓰므로 같은 비율(547/440)로 작게 그린다
        static void ApplyEnemyPanel(Image image, Sprite frame)
        {
            bool sliced = frame != null && frame.border != Vector4.zero;
            image.sprite = sliced ? frame : null;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.color = sliced ? Color.white : TitleScreenLayout.EnemyAreaColor;
            image.pixelsPerUnitMultiplier = sliced ? frame.rect.width / UiPrefabBuilder.CardSize.x : 1f;
        }

        /// <summary>배경: 그림이 있으면 화면을 꽉 덮게(비율은 지키고 넘치는 쪽은 잘림), 없으면 어두운 단색.</summary>
        public static void ApplyBackground(Image image, MenuSkin skin)
        {
            Sprite sprite = skin.TitleBackground;
            image.sprite = sprite;
            image.color = sprite != null ? Color.white : EmptyBackground;
            image.raycastTarget = false;
            var fitter = image.GetComponent<AspectRatioFitter>();
            if (sprite == null)
            {
                if (fitter != null) Object.DestroyImmediate(fitter);
                UiPrefabBuilder.Fill((RectTransform)image.transform);
                return;
            }
            if (fitter == null) fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
        }
    }
}
