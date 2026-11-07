using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>설정 창의 임시 배치를 만든다(프리팹으로 저장하는 것은 UiPrefabBuilder). 에디터 전용.
    /// 왼쪽에 항목 이름, 오른쪽에 막대·버튼, 아래에 초기화·취소·확인. 플레이 시간 표시 버튼을 배치한다.</summary>
    static class SettingsWindowLayout
    {
        const float LabelX = -300f;
        const float ControlX = 150f;

        public static GameObject Build(MenuData data, TMP_FontAsset font, GameObject buttonPrefab)
        {
            var root = new GameObject("SettingsWindow", typeof(RectTransform));
            UiPrefabBuilder.Fill((RectTransform)root.transform);
            root.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);   // 뒤 화면을 어둡게 하고 클릭을 막는다
            Transform panel = UiFactory.Box(root.transform, "Panel", Vector2.zero, new Vector2(1000f, 760f), UiFactory.Panel).transform;
            UiFactory.Label(panel, "Title", "설정", font, 48f, new Vector2(0f, 320f), new Vector2(900f, 64f), TextAlignmentOptions.Center, UiFactory.Text, true);

            Slider master = SliderRow(panel, font, "Master", "전체 음량", 220f);
            Slider sfx = SliderRow(panel, font, "Sfx", "효과음", 150f);
            Slider bgm = SliderRow(panel, font, "Bgm", "배경음", 80f);

            RowLabel(panel, font, "Resolution", "해상도", -10f);
            Button previous = UiPrefabBuilder.PlaceButton(buttonPrefab, panel, "PreviousResolution", "<", new Vector2(-50f, -10f), new Vector2(80f, 64f));
            var resolution = UiFactory.Label(panel, "ResolutionLabel", "1920 × 1080", font, 32f, new Vector2(ControlX, -10f), new Vector2(280f, 64f), TextAlignmentOptions.Center, UiFactory.Text);
            Button next = UiPrefabBuilder.PlaceButton(buttonPrefab, panel, "NextResolution", ">", new Vector2(350f, -10f), new Vector2(80f, 64f));

            RowLabel(panel, font, "Fullscreen", "전체 화면", -100f);
            Button fullscreen = UiPrefabBuilder.PlaceButton(buttonPrefab, panel, "Fullscreen", "켜짐", new Vector2(ControlX, -100f), new Vector2(300f, 64f));

            RowLabel(panel, font, "Keys", "조작키 변경", -180f);
            Later(panel, font, "KeysLater", -180f);
            RowLabel(panel, font, "PlayTime", "플레이 시간 표시", -240f);
            Button playTime = UiPrefabBuilder.PlaceButton(buttonPrefab, panel, "PlayTime", "꺼짐", new Vector2(ControlX, -240f), new Vector2(300f, 64f));

            var buttonSize = new Vector2(260f, 72f);
            Button reset = UiPrefabBuilder.PlaceButton(buttonPrefab, panel, "Reset", "설정 초기화", new Vector2(-320f, -320f), buttonSize);
            Button cancel = UiPrefabBuilder.PlaceButton(buttonPrefab, panel, "Cancel", "취소", new Vector2(0f, -320f), buttonSize);
            Button confirm = UiPrefabBuilder.PlaceButton(buttonPrefab, panel, "Confirm", "확인", new Vector2(320f, -320f), buttonSize);

            var window = new SerializedObject(root.AddComponent<SettingsWindow>());
            UiPrefabBuilder.Set(window, "_data", data);
            UiPrefabBuilder.Set(window, "_master", master);
            UiPrefabBuilder.Set(window, "_sfx", sfx);
            UiPrefabBuilder.Set(window, "_bgm", bgm);
            UiPrefabBuilder.Set(window, "_previousResolution", previous);
            UiPrefabBuilder.Set(window, "_nextResolution", next);
            UiPrefabBuilder.Set(window, "_resolutionLabel", resolution);
            UiPrefabBuilder.Set(window, "_fullscreenButton", fullscreen);
            UiPrefabBuilder.Set(window, "_fullscreenLabel", fullscreen.GetComponentInChildren<TMP_Text>());
            UiPrefabBuilder.Set(window, "_playTimeButton", playTime);
            UiPrefabBuilder.Set(window, "_playTimeLabel", playTime.GetComponentInChildren<TMP_Text>());
            UiPrefabBuilder.Set(window, "_resetButton", reset);
            UiPrefabBuilder.Set(window, "_cancelButton", cancel);
            UiPrefabBuilder.Set(window, "_confirmButton", confirm);
            window.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        static Slider SliderRow(Transform panel, TMP_FontAsset font, string name, string text, float y)
        {
            RowLabel(panel, font, name, text, y);
            return UiFactory.Slider(panel, name + "Slider", new Vector2(ControlX, y), new Vector2(500f, 28f));
        }

        static void RowLabel(Transform panel, TMP_FontAsset font, string name, string text, float y) =>
            UiFactory.Label(panel, name + "Label", text, font, 30f, new Vector2(LabelX, y), new Vector2(300f, 64f), TextAlignmentOptions.Left, UiFactory.Text);

        static void Later(Transform panel, TMP_FontAsset font, string name, float y) =>
            UiFactory.Label(panel, name, "2차에서 만든다", font, 26f, new Vector2(ControlX, y), new Vector2(500f, 50f), TextAlignmentOptions.Center, UiFactory.SubText);
    }
}
