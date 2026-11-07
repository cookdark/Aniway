using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>버프 선택 창 프리팹 2개(카드·창)를 처음 한 번 만든다. 에디터 전용.
    /// 이미 있으면 그대로 쓴다 → 디자인을 입힌 뒤 메뉴를 다시 눌러도 덮어쓰지 않는다. 카드는 프리팹 하나를 창 안에서 두 번 쓴다.
    /// 배치는 1920×1080 기준(가운데가 0, 0)의 임시 상자다. 그림·색·글꼴·위치는 프리팹에서 바꾼다.</summary>
    static class BuffPanelBuilder
    {
        const string Folder = "Assets/_Aniway/Prefabs/UI";
        const string CardPath = Folder + "/BuffCard.prefab";
        public const string PanelPath = Folder + "/BuffPanel.prefab";
        static readonly Vector2 CardSize = new Vector2(460f, 560f);
        static readonly Vector2[] CardPositions = { new Vector2(-270f, 0f), new Vector2(270f, 0f) };
        static readonly Color EmptyIcon = new Color(0.3f, 0.34f, 0.42f);

        public static GameObject LoadOrCreatePanel()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath);
            if (existing != null) return existing;
            if (TMP_Settings.instance == null)
                throw new System.InvalidOperationException("TextMeshPro 기본 파일이 없다. Window → TextMeshPro → Import TMP Essential Resources를 먼저 누른다");
            TMP_FontAsset font = UiAssetBuilder.LoadOrCreateFont();
            Sprite frame = UiAssetBuilder.LoadOrCreateFrame();
            GameObject button = UiPrefabBuilder.LoadOrCreateButton(font, frame);
            GameObject card = LoadOrCreateCard(font, frame);

            // 창은 따로 캔버스를 가져서 어느 씬에든 끌어 놓기만 하면 된다. HUD보다 위, 장면 전환 막(1000)보다 아래
            var root = new GameObject("BuffPanel", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            UiPrefabBuilder.Scaler(root.AddComponent<CanvasScaler>());
            root.AddComponent<GraphicRaycaster>();

            Transform window = UiFactory.Stretch(root.transform, "Window");
            window.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.7f);   // 뒤 화면을 어둡게 하고 클릭을 막는다
            UiFactory.Label(window, "Title", "버프 선택", font, 56f, new Vector2(0f, 400f), new Vector2(1200f, 72f), TextAlignmentOptions.Center, UiFactory.Text, true);
            UiFactory.Label(window, "Subtitle", "보스 클리어 보상 — 하나를 고르세요", font, 30f, new Vector2(0f, 340f), new Vector2(1400f, 44f), TextAlignmentOptions.Center, UiFactory.SubText);
            var cards = new BuffCard[CardPositions.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(card, window);
                go.name = $"Card{i + 1}";
                ((RectTransform)go.transform).anchoredPosition = CardPositions[i];
                cards[i] = go.GetComponent<BuffCard>();
            }
            var message = UiFactory.Label(window, "Message", "버프 하나를 고르세요.", font, 28f, new Vector2(0f, -330f), new Vector2(1400f, 44f), TextAlignmentOptions.Center, UiFactory.Text);
            Button confirm = UiPrefabBuilder.PlaceButton(button, window, "Confirm", "선택", new Vector2(0f, -410f), UiPrefabBuilder.ButtonSize);

            var panel = new SerializedObject(root.AddComponent<BuffSelectPanel>());
            UiPrefabBuilder.Set(panel, "_window", window.gameObject);
            SerializedProperty list = panel.FindProperty("_cards");
            list.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            UiPrefabBuilder.Set(panel, "_confirm", confirm);
            UiPrefabBuilder.Set(panel, "_message", message);
            panel.ApplyModifiedPropertiesWithoutUndo();
            window.gameObject.SetActive(false);   // 편집 중에 Game 창을 가리지 않게 꺼 둔다(실행하면 열 때 켜진다)
            return Save(root, PanelPath);
        }

        // 카드: 바탕 + 버튼 + 그림·이름·수치·효과·대상 + 고른 표시(굵은 테두리)·마우스 올림 테두리
        static GameObject LoadOrCreateCard(TMP_FontAsset font, Sprite frame)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(CardPath);
            if (existing != null) return existing;
            var root = new GameObject("BuffCard", typeof(RectTransform));
            ((RectTransform)root.transform).sizeDelta = CardSize;
            var face = root.AddComponent<Image>();
            face.color = UiFactory.Panel;
            var button = root.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Transform t = root.transform;

            var icon = UiFactory.Box(t, "Icon", new Vector2(0f, 150f), new Vector2(180f, 180f), EmptyIcon);
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            var name = UiFactory.Label(t, "Name", "버프 이름", font, 40f, new Vector2(0f, 20f), new Vector2(420f, 56f), TextAlignmentOptions.Center, UiFactory.Text, true);
            var amount = UiFactory.Label(t, "Amount", "+20%", font, 48f, new Vector2(0f, -45f), new Vector2(420f, 60f), TextAlignmentOptions.Center, UiFactory.Highlight, true);
            var effect = UiFactory.Label(t, "Effect", "효과", font, 28f, new Vector2(0f, -120f), new Vector2(420f, 80f), TextAlignmentOptions.Center, UiFactory.Text);
            var target = UiFactory.Label(t, "Target", "대상: 파티 전체", font, 24f, new Vector2(0f, -185f), new Vector2(420f, 36f), TextAlignmentOptions.Center, UiFactory.SubText);
            // 2스테이지 추천 동물 태그(동물 아이콘) 자리. 아직 비워 두고 꺼 둔다
            UiFactory.Rect(t, "RecommendTag", new Vector2(0f, -240f), new Vector2(420f, 44f)).gameObject.SetActive(false);

            GameObject selected = UiFactory.Frame(t, "SelectedBorder", frame, 0.375f, UiFactory.Highlight);   // 굵은 테두리(약 8px)
            selected.SetActive(false);
            GameObject hover = UiFactory.Frame(t, "HoverBorder", frame, 1f, UiFactory.Highlight);             // 얇은 테두리(3px)
            hover.SetActive(false);
            var menu = new SerializedObject(root.AddComponent<MenuButton>());
            UiPrefabBuilder.Set(menu, "_hoverBorder", hover);
            menu.ApplyModifiedPropertiesWithoutUndo();

            var view = new SerializedObject(root.AddComponent<BuffCard>());
            UiPrefabBuilder.Set(view, "_icon", icon);
            UiPrefabBuilder.Set(view, "_name", name);
            UiPrefabBuilder.Set(view, "_effect", effect);
            UiPrefabBuilder.Set(view, "_amount", amount);
            UiPrefabBuilder.Set(view, "_target", target);
            UiPrefabBuilder.Set(view, "_selectedBorder", selected);
            view.FindProperty("_emptyIconColor").colorValue = EmptyIcon;
            view.ApplyModifiedPropertiesWithoutUndo();
            return Save(root, CardPath);
        }

        static GameObject Save(GameObject root, string path)
        {
            EnemyTestPrefabBuilder.EnsureFolder(Folder);
            Debug.Log("[버프] 새 프리팹: " + path);
            return EnemyTestPrefabBuilder.Save(root, path);
        }
    }
}
