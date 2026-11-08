using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>설정 창의 배치를 만든다(프리팹으로 저장하는 것은 UiPrefabBuilder). 에디터 전용.
    /// 바깥 창(제목 포함) → 탭마다 내용 판 하나(SettingsPageLayout) → 위쪽 탭 3개(소리·화면·조작키) → 아래 버튼 3개(세팅 초기화·확인·취소).
    /// 탭·내용 그림에는 글자가 들어 있어서 글자를 따로 올리지 않는다. 자리는 피그마 설정 창(1139×997 — 창 그림과 같은 크기)과 그림에서 잰 값이고,
    /// 창 가운데가 (0, 0)이다. 그림(MenuSkin)이 없는 칸은 임시 상자 + 글자로 그린다.</summary>
    static class SettingsWindowLayout
    {
        const string ControlsPath = "Assets/_Aniway/Scripts/Characters/Input/PlayerControls.inputactions";

        static readonly Vector2 WindowBox = new Vector2(1048f, 960f);      // 창 그림이 없을 때
        static readonly Vector2 TitlePosition = new Vector2(0f, 424f);     // 창 그림이 없을 때만 '설정' 글자(그림에는 제목이 들어 있다)
        const float TabY = 285.5f, TabSpacing = 288f;
        const float TabWidth = 270f;   // 탭 그림 크기가 서로 달라서, 평소 그림 너비를 이 값으로 맞춘다(고른 그림도 같은 배율)
        static readonly Vector2 TabBox = new Vector2(270f, 74f);
        // 내용 판 자리: 그림의 금테 가운데가 피그마 내용 상자 가운데에 오게(조작키 그림은 금테가 조금 더 길고 아래로 치우쳐 있다)
        static readonly Vector2 SoundCenter = new Vector2(0f, -42f);
        static readonly Vector2 ScreenCenter = new Vector2(0f, -42f);
        static readonly Vector2 KeysCenter = new Vector2(0f, -48f);
        static readonly Vector2 PageBox = new Vector2(892f, 570f);
        static readonly Vector2 KeysPageBox = new Vector2(892f, 580f);
        const float BottomY = -383f, BottomSpacing = 293.5f;   // 피그마보다 6 아래 — 조작키 그림의 아래 금테와 겹치지 않게
        static readonly Vector2 BottomBox = new Vector2(234f, 53f);
        static readonly Vector2 BottomBigBox = new Vector2(298f, 68f);

        // 창 뒤 화면 전체를 덮는 반투명 검정(시험값). 이 프로젝트는 선형 색 공간이라 반투명을 빛의 양으로 섞어서 피그마(감마)보다 옅게 보인다.
        // 피그마·미리보기의 검정 65%(뒤 밝기 35%)와 같아 보이려면 Unity에서는 90%가 필요하다(0.35^2.2 ≈ 0.1 → 1 − 0.1)
        static readonly Color DimColor = new Color(0f, 0f, 0f, 0.9f);
        static readonly Color WindowFace = new Color(0.14f, 0.1f, 0.09f);
        static readonly Color SelectedFace = new Color(0.5f, 0.33f, 0.1f);   // 탭 그림이 없을 때 고른 탭
        static readonly Color Gold = new Color(0.86f, 0.6f, 0.26f);
        static readonly Color TitleGold = new Color(1f, 0.8f, 0.3f);

        public static GameObject Build(MenuData data, TMP_FontAsset font, MenuSkin skin)
        {
            var root = new GameObject("SettingsWindow", typeof(RectTransform));
            UiPrefabBuilder.Fill((RectTransform)root.transform);
            Dim(root.transform);
            Transform window = Window(root.transform, font, skin);
            Transform soundPage = SettingsPageLayout.Page(window, "SoundPage", SoundCenter, skin.ContentSound, PageBox);
            Transform screenPage = SettingsPageLayout.Page(window, "ScreenPage", ScreenCenter, skin.ContentScreen, PageBox);
            Transform keysPage = SettingsPageLayout.Page(window, "KeysPage", KeysCenter, skin.ContentKeys, KeysPageBox);
            VolumeStepper[] volumes = SettingsPageLayout.Sound(soundPage, font, skin);
            var screen = SettingsPageLayout.Screen(screenPage, font, skin, data.Resolutions);
            SettingsPageLayout.Keys(keysPage, font, skin, AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath));
            SettingsTabs tabs = Tabs(window, font, skin, new[] { soundPage.gameObject, screenPage.gameObject, keysPage.gameObject });

            Button reset = Bottom(window, "Reset", "세팅 초기화", -BottomSpacing, skin.BottomButton, BottomBox, 26f, font);
            Button confirm = Bottom(window, "Confirm", "확인", 0f, skin.BottomButtonBig != null ? skin.BottomButtonBig : skin.BottomButton, BottomBigBox, 32f, font);
            Button cancel = Bottom(window, "Cancel", "취소", BottomSpacing, skin.BottomButton, BottomBox, 26f, font);

            var so = new SerializedObject(root.AddComponent<SettingsWindow>());
            UiPrefabBuilder.Set(so, "_data", data);
            UiPrefabBuilder.Set(so, "_tabs", tabs);
            UiPrefabBuilder.Set(so, "_master", volumes[0]);
            UiPrefabBuilder.Set(so, "_sfx", volumes[1]);
            UiPrefabBuilder.Set(so, "_bgm", volumes[2]);
            SetArray(so.FindProperty("_resolutionButtons"), screen.Resolutions);
            UiPrefabBuilder.Set(so, "_fullscreen", screen.Fullscreen);
            UiPrefabBuilder.Set(so, "_playTime", screen.PlayTime);
            UiPrefabBuilder.Set(so, "_resetButton", reset);
            UiPrefabBuilder.Set(so, "_cancelButton", cancel);
            UiPrefabBuilder.Set(so, "_confirmButton", confirm);
            UiPrefabBuilder.Set(so, "_backAction", TitleSceneBuilder.FindAction("Back"));
            so.ApplyModifiedPropertiesWithoutUndo();

            // 프리팹에서 보이는 처음 모습: 소리 탭, 기본값
            tabs.Show(0);
            volumes[0].Show(data.DefaultMaster);
            volumes[1].Show(data.DefaultSfx);
            volumes[2].Show(data.DefaultBgm);
            screen.Fullscreen.Show(data.DefaultFullscreen);
            screen.PlayTime.Show(false);
            return root;
        }

        // 맨 뒤 자식 'Dim': 화면 전체를 덮는 반투명 검정 → 뒤 화면이 어두워지고, 뒤 버튼이 눌리지 않게 클릭을 막는다(동물 선택 화면의 Dim과 같은 방식)
        static void Dim(Transform root)
        {
            Image dim = UiFactory.Stretch(root, "Dim").gameObject.AddComponent<Image>();
            dim.color = DimColor;
        }

        // 창: 화면 가운데(정수 자리)의 빈 칸 + 자식 그림 'Frame'(제목판 포함, 원래 크기 — 1080p 정수 픽셀에 맞춤).
        // 그림이 없으면 상자 + 금색 테두리 + '설정' 글자
        static Transform Window(Transform root, TMP_FontAsset font, MenuSkin skin)
        {
            Sprite art = skin.SettingsWindow;
            RectTransform window = UiFactory.Rect(root, "Window", Vector2.zero, art != null ? TitleScreenLayout.NativeSize(art) : WindowBox);
            Image frame = SettingsPageLayout.ArtImage(window, "Frame", Vector2.zero, window.sizeDelta, art);
            if (art != null) return window;
            frame.color = WindowFace;
            UiFactory.Frame(frame.transform, "Border", UiAssetBuilder.LoadOrCreateFrame(), 0.5f, Gold);
            TextMeshProUGUI title = UiFactory.Label(window, "Title", "설정", font, 48f, TitlePosition, new Vector2(400f, 64f), TextAlignmentOptions.Center, TitleGold, true);
            title.fontSharedMaterial = UiAssetBuilder.LoadOrCreateOutlineMaterial(font);
            return window;
        }

        // 탭 3개: 탭 그림(아이콘·글자 포함)을 같은 너비로 맞춰 놓고, 자식으로 '고른 모양'(금색 그림)을 겹쳐 둔다 → SettingsTabs가 켜고 끈다.
        // 그림이 없으면 상자 + 글자, 고른 모양은 밝은 상자
        static SettingsTabs Tabs(Transform window, TMP_FontAsset font, MenuSkin skin, GameObject[] pages)
        {
            Transform tabRow = UiFactory.Rect(window, "Tabs", Vector2.zero, Vector2.zero);
            string[] labels = { "소리", "화면", "조작키" };
            Sprite[] normals = { skin.TabSoundNormal, skin.TabScreenNormal, skin.TabKeysNormal };
            Sprite[] selected = { skin.TabSoundSelected, skin.TabScreenSelected, skin.TabKeysSelected };
            var buttons = new Button[labels.Length];
            var looks = new GameObject[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                bool art = normals[i] != null && selected[i] != null;
                float scale = art ? TabWidth / TitleScreenLayout.NativeSize(normals[i]).x : 1f;
                Vector2 position = new Vector2((i - 1) * TabSpacing, TabY);
                buttons[i] = SettingsPageLayout.ArtButton(tabRow, "Tab" + i, position, art ? TitleScreenLayout.NativeSize(normals[i]) * scale : TabBox,
                    art ? normals[i] : null, "", font, 30f);
                Image look = SettingsPageLayout.ArtImage(buttons[i].transform, "Selected", Vector2.zero,
                    art ? TitleScreenLayout.NativeSize(selected[i]) * scale : TabBox, art ? selected[i] : null);
                looks[i] = look.gameObject;
                if (art) continue;
                look.color = SelectedFace;
                TextMeshProUGUI label = UiFactory.Label(buttons[i].transform, "Label", labels[i], font, 30f, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, UiFactory.Text, true);
                UiPrefabBuilder.Fill((RectTransform)label.transform);
            }
            var tabs = tabRow.gameObject.AddComponent<SettingsTabs>();
            var so = new SerializedObject(tabs);
            SetArray(so.FindProperty("_tabs"), buttons);
            SetArray(so.FindProperty("_selectedLooks"), looks);
            SetArray(so.FindProperty("_pages"), pages);
            so.ApplyModifiedPropertiesWithoutUndo();
            return tabs;
        }

        static void SetArray(SerializedProperty list, Object[] values)
        {
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        static Button Bottom(Transform window, string name, string text, float x, Sprite sprite, Vector2 box, float fontSize, TMP_FontAsset font) =>
            SettingsPageLayout.ArtButton(window, name, new Vector2(x, BottomY), SettingsPageLayout.SizeOf(sprite, box), sprite, text, font, fontSize);
    }
}
