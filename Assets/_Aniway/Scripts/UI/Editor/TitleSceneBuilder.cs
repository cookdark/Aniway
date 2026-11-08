using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>메뉴 AniWay → 타이틀 화면 만들기. 1차 임시 화면(데이터·프리팹·Title 씬)과 출발 시험 씬을 만들고 Build Settings 맨 앞에 둔다. 에디터 전용.
    /// 이미 있는 파일은 덮어쓰지 않는다 → 만든 뒤에는 그 씬·프리팹이 정식 파일이고, 고칠 때는 에디터에서 고친다.</summary>
    static class TitleSceneBuilder
    {
        const string Title = "타이틀 화면 만들기";
        public const string ScenePath = "Assets/_Aniway/Scenes/Title.unity";
        const string MenuControlsPath = "Assets/_Aniway/Scripts/UI/Input/MenuControls.inputactions";

        [MenuItem("AniWay/타이틀 화면 만들기")]
        static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "플레이를 멈춘 뒤에 다시 눌러 주세요.", "확인");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            try
            {
                // 필요한 것부터 확인한다. 없으면 아무것도 바꾸기 전에 멈춘다
                AudioMixerGroup sfx = UiAssetBuilder.CheckRequirements();
                FindAction("Confirm");
                FindAction("Back");
                RunStartSceneBuilder.CheckRequirements();

                // 데이터와 프리팹: 없을 때만 만든다
                TMP_FontAsset font = UiAssetBuilder.LoadOrCreateFont();
                Sprite frame = UiAssetBuilder.LoadOrCreateFrame();
                MenuData data = UiAssetBuilder.LoadOrCreateMenuData();
                UiAssetBuilder.LoadOrCreatePalette();
                UiAssetBuilder.LoadOrCreateCards();
                UiAssetBuilder.LoadOrCreateRoster();
                UiPrefabBuilder.LoadOrCreateButton(font, frame);
                UiPrefabBuilder.LoadOrCreateCard(font, frame);
                UiPrefabBuilder.LoadOrCreateServices(data, sfx);
                UiPrefabBuilder.LoadOrCreateSettings(data, font);
                AssetDatabase.SaveAssets();

                var made = new List<string>();
                if (!File.Exists(RunStartSceneBuilder.ScenePath)) { RunStartSceneBuilder.BuildScene(); made.Add("Test_RunStart"); }
                if (!File.Exists(ScenePath)) { BuildScene(); made.Add("Title"); }
                SetBuildOrder();
                EditorSceneManager.OpenScene(ScenePath);
                string scenes = made.Count > 0 ? "새 씬: " + string.Join(", ", made) : "씬은 이미 있어서 그대로 두었다";
                Debug.Log($"[{Title}] 완료 — {scenes}. Build Settings 맨 앞: Title → Test_RunStart. ▶ 플레이 → Game 창을 16:9(1920×1080)로");
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "만들지 못했습니다: " + e.Message + "\nConsole을 확인해 주세요.", "확인");
            }
        }

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // 새 씬을 열면 Unity가 쓰지 않는 에셋을 메모리에서 내려 참조가 끊길 수 있다 → 씬에 넣을 것은 여기서 다시 읽는다
            TMP_FontAsset font = UiAssetBuilder.LoadOrCreateFont();
            Sprite frame = UiAssetBuilder.LoadOrCreateFrame();
            MenuData data = UiAssetBuilder.LoadOrCreateMenuData();
            GameObject button = UiPrefabBuilder.LoadOrCreateButton(font, frame);
            GameObject card = UiPrefabBuilder.LoadOrCreateCard(font, frame);

            BuildCamera();
            var events = new GameObject("EventSystem", typeof(EventSystem));
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();   // 마우스 클릭·위치를 Input System으로 받는다
            PrefabUtility.InstantiatePrefab(UiPrefabBuilder.LoadOrCreateServices(data, null));
            Transform canvas = BuildCanvas();
            MenuSkin skin = MenuSkinLoader.LoadOrCreate();
            StartScreenSkinner.ApplyBackground(UiFactory.Stretch(canvas, "Background").gameObject.AddComponent<Image>(), skin);
            var settingsObject = (GameObject)PrefabUtility.InstantiatePrefab(UiPrefabBuilder.LoadOrCreateSettings(data, font), canvas);
            var settings = settingsObject.GetComponent<SettingsWindow>();
            TitleScreenLayout.Build(canvas, font, button, card, settings, data, UiAssetBuilder.LoadOrCreatePalette(),
                UiAssetBuilder.LoadOrCreateCards(), FindAction("Confirm"), FindAction("Back"), skin);
            settingsObject.transform.SetAsLastSibling();     // 창이 두 화면 위에 그려지게
            settingsObject.SetActive(false);

            EnemyTestPrefabBuilder.EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("씬을 저장하지 못했다: " + ScenePath);
        }

        static void BuildCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.transform.position = new Vector3(0f, 0f, -10f);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            go.AddComponent<AudioListener>();
        }

        // 화면 고정 캔버스. 1920×1080 기준으로 늘리고 줄인다. 픽셀 그림이 칸에 맞게 자리를 정수 픽셀에 붙인다
        static Transform BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            UiPrefabBuilder.Scaler(go.AddComponent<CanvasScaler>());
            go.AddComponent<GraphicRaycaster>();
            return go.transform;
        }

        /// <summary>메뉴 입력(MenuControls)에서 이름으로 행동 연결을 찾는다(Confirm·Back).</summary>
        public static InputActionReference FindAction(string actionName)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(MenuControlsPath))
                if (asset is InputActionReference reference && reference.action != null && reference.action.name == actionName) return reference;
            throw new System.InvalidOperationException($"입력 '{actionName}'을 찾지 못했다: {MenuControlsPath}");
        }

        // Title과 출발 시험 씬을 맨 앞에 두고, 원래 있던 씬은 그 뒤에 그대로 둔다
        static void SetBuildOrder()
        {
            string[] first = { ScenePath, RunStartSceneBuilder.ScenePath };
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in first) scenes.Add(new EditorBuildSettingsScene(path, true));
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                if (System.Array.IndexOf(first, scene.path) < 0) scenes.Add(scene);
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
