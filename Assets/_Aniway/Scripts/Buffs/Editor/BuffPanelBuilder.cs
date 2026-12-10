using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>버프 선택 창 프리팹 2개(카드·창)를 만든다. 에디터 전용.
    /// LoadOrCreatePanel은 없을 때만 만들고(버프 연결 메뉴), Rebuild는 지금 배치·그림으로 같은 경로에 덮어쓴다(메뉴 '게임 안 창 디자인 입히기').
    /// 배치는 피그마 '버프 선택창'(1920×1080 완성 화면)에서 잰 값이다(가운데가 0, 0). 카드는 프리팹 하나를 창 안에서 두 번 쓴다.</summary>
    static class BuffPanelBuilder
    {
        const string Folder = "Assets/_Aniway/Prefabs/UI";
        const string CardPath = Folder + "/BuffCard.prefab";
        public const string PanelPath = Folder + "/BuffPanel.prefab";
        static readonly Vector2[] CardPositions = { new Vector2(-390f, -18f), new Vector2(390f, -18f) };
        static readonly Vector2 TitleCenter = new Vector2(0f, 443f);
        const float TitleScale = 1.5f;                                   // 제목판 그림(595×67) → 시안 크기
        static readonly Vector2 TitleBox = new Vector2(740f, 90f);       // 제목판 그림이 없을 때
        static readonly Vector2 SubtitleCenter = new Vector2(0f, 353f);
        static readonly Vector2 ConfirmCenter = new Vector2(0f, -430f);
        const float ConfirmLabelSize = 44f;                              // 타이틀 버튼과 같은 굵은 글자
        // 창 뒤 게임 화면을 덮는 검정(시험값). 선형 색 공간이라 90%가 피그마의 65%와 같은 어둡기(설정 창과 같다)
        static readonly Color Dim = new Color(0f, 0f, 0f, 0.9f);

        public static GameObject LoadOrCreatePanel()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath);
            return existing != null ? existing : Rebuild(MenuSkinLoader.LoadOrCreate(), UiAssetBuilder.LoadOrCreateCards());
        }

        /// <summary>카드·창 프리팹을 지금 배치·그림으로 다시 만들어 같은 경로에 덮어쓴다. PlayerBase가 가리키는 연결은 그대로다.</summary>
        public static GameObject Rebuild(MenuSkin skin, AnimalCardData[] animals)
        {
            if (TMP_Settings.instance == null)
                throw new System.InvalidOperationException("TextMeshPro 기본 파일이 없다. Window → TextMeshPro → Import TMP Essential Resources를 먼저 누른다");
            TMP_FontAsset font = UiAssetBuilder.LoadOrCreateFont();
            Sprite frame = UiAssetBuilder.LoadOrCreateFrame();
            GameObject button = UiPrefabBuilder.LoadOrCreateButton(font, frame);
            GameObject card = Save(BuffCardLayout.Build(font, frame, skin), CardPath);
            return Save(BuildPanel(font, button, card, skin, animals), PanelPath);
        }

        static GameObject BuildPanel(TMP_FontAsset font, GameObject button, GameObject card, MenuSkin skin, AnimalCardData[] animals)
        {
            // 창은 따로 캔버스를 가져서 어느 씬에든 만들기만 하면 된다. HUD보다 위, 장면 전환 막(1000)보다 아래
            var root = new GameObject("BuffPanel", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            UiPrefabBuilder.Scaler(root.AddComponent<CanvasScaler>());
            root.AddComponent<GraphicRaycaster>();

            Transform window = UiFactory.Stretch(root.transform, "Window");
            window.gameObject.AddComponent<Image>().color = Dim;   // 뒤 화면을 어둡게 하고 클릭을 막는다
            TMP_Text title = Title(window, font, skin);
            TMP_Text subtitle = UiFactory.Label(window, "Subtitle", "2개의 버프 중 1개를 선택하세요.", font, 24f, SubtitleCenter, new Vector2(1200f, 34f),
                TextAlignmentOptions.Center, UiFactory.Text);
            var cards = new BuffCard[CardPositions.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(card, window);
                go.name = $"Card{i + 1}";
                ((RectTransform)go.transform).anchoredPosition = CardPositions[i];
                cards[i] = go.GetComponent<BuffCard>();
            }
            Vector2 buttonSize = skin.HasButtonArt ? TitleScreenLayout.NativeSize(skin.ButtonNormal) : UiPrefabBuilder.ButtonSize;
            Button confirm = UiPrefabBuilder.PlaceButton(button, window, "Confirm", "선택하기", ConfirmCenter, buttonSize);
            TMP_Text confirmLabel = confirm.GetComponentInChildren<TMP_Text>();
            confirmLabel.fontSize = ConfirmLabelSize;
            confirmLabel.fontStyle = FontStyles.Bold;

            var panel = new SerializedObject(root.AddComponent<BuffSelectPanel>());
            UiPrefabBuilder.Set(panel, "_window", window.gameObject);
            BuffCardLayout.SetArray(panel.FindProperty("_cards"), cards);
            UiPrefabBuilder.Set(panel, "_confirm", confirm);
            UiPrefabBuilder.Set(panel, "_title", title);
            UiPrefabBuilder.Set(panel, "_subtitle", subtitle);
            BuffCardLayout.SetArray(panel.FindProperty("_animalCards"), animals);
            panel.ApplyModifiedPropertiesWithoutUndo();
            window.gameObject.SetActive(false);   // 편집 중에 Game 창을 가리지 않게 꺼 둔다(실행하면 열 때 켜진다)
            return root;
        }

        // 제목판: 그림(빈 판)을 같은 비율로 1.5배, 그 위에 제목 글자. 그림이 없으면 상자
        static TMP_Text Title(Transform window, TMP_FontAsset font, MenuSkin skin)
        {
            Sprite art = skin.BuffTitle;
            Vector2 size = art != null ? TitleScreenLayout.NativeSize(art) * TitleScale : TitleBox;
            Image plate = UiFactory.Box(window, "TitlePlate", TitleCenter, size, art != null ? Color.white : UiFactory.Panel);
            plate.sprite = art;
            plate.raycastTarget = false;
            return UiFactory.Label(window, "Title", "1스테이지 버프 선택", font, 48f, TitleCenter, new Vector2(700f, 70f), TextAlignmentOptions.Center, UiFactory.Text, true);
        }

        static GameObject Save(GameObject root, string path)
        {
            EnemyTestPrefabBuilder.EnsureFolder(Folder);
            Debug.Log("[버프] 프리팹 저장: " + path);
            return EnemyTestPrefabBuilder.Save(root, path);
        }
    }
}
