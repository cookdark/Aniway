using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → 시작 화면 디자인 입히기'(에디터 전용). 그림이 온 만큼 입히고, 없는 것은 임시 상자로 둔다. 다시 눌러도 같은 결과다.
    /// ① 버튼 세 모양(button_normal·hover·pressed)의 크기가 다르면 가장 큰 크기로 가운데 맞춰 투명 여백을 붙인다
    /// → ② MenuSkin의 빈 칸을 UI/Sprites/Start 폴더의 같은 이름 그림으로 채운다(Inspector에서 넣은 그림은 그대로)
    /// → ③ 버튼 프리팹(MenuButton — 타이틀·설정 창·버프 창이 같이 쓴다)을 그림 바꾸기 방식으로 → ④ Title 씬의 배경과 타이틀 화면을 다시 입힌다.</summary>
    static class StartScreenSkinner
    {
        const string Title = "시작 화면 디자인 입히기";
        const string SkinPath = "Assets/_Aniway/ScriptableObjects/UI/MenuSkin.asset";
        static readonly string[] ButtonFiles = { "button_normal", "button_hover", "button_pressed" };
        static readonly Color EmptyBackground = new Color(0.07f, 0.08f, 0.11f);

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
                EqualizeButtons();
                MenuSkin skin = LoadOrCreateSkin();
                ApplyButtonPrefab(skin);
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

        /// <summary>그림 목록 에셋. 빈 칸은 폴더의 같은 이름 그림으로 채운다.</summary>
        public static MenuSkin LoadOrCreateSkin()
        {
            var skin = AssetDatabase.LoadAssetAtPath<MenuSkin>(SkinPath);
            if (skin == null)
            {
                EnemyTestPrefabBuilder.EnsureFolder(Path.GetDirectoryName(SkinPath).Replace('\\', '/'));
                skin = ScriptableObject.CreateInstance<MenuSkin>();
                AssetDatabase.CreateAsset(skin, SkinPath);
            }
            bool changed = Fill(ref skin.TitleBackground, "title_bg");
            changed |= Fill(ref skin.TitlePanel, "title_panel");
            changed |= Fill(ref skin.ButtonNormal, ButtonFiles[0]);
            changed |= Fill(ref skin.ButtonHover, ButtonFiles[1]);
            changed |= Fill(ref skin.ButtonPressed, ButtonFiles[2]);
            if (changed)
            {
                EditorUtility.SetDirty(skin);
                AssetDatabase.SaveAssetIfDirty(skin);
            }
            return skin;
        }

        static bool Fill(ref Sprite slot, string file)
        {
            if (slot != null) return false;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{StartArtImporter.Folder}{file}.png");
            if (sprite == null) return false;
            slot = sprite;
            return true;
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

            ApplyBackground(background.GetComponent<Image>(), skin);
            var button = AssetDatabase.LoadAssetAtPath<GameObject>(UiPrefabBuilder.ButtonPath);
            TitleScreenLayout.BuildTitle(title, UiAssetBuilder.LoadOrCreateFont(), button, select.gameObject, settings, skin);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.InvalidOperationException("Title 씬을 저장하지 못했다");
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
