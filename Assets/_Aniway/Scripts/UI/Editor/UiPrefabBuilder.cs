using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>타이틀 화면의 프리팹 4개(버튼·카드·설정 창·전환/소리)를 처음 한 번 만든다. 에디터 전용.
    /// 이미 있으면 그대로 쓴다 → 디자인을 입힌 뒤 메뉴를 다시 눌러도 덮어쓰지 않는다. 버튼·카드는 이 프리팹 하나를 모든 곳이 같이 쓴다.</summary>
    static class UiPrefabBuilder
    {
        const string Folder = "Assets/_Aniway/Prefabs/UI";
        public const string ButtonPath = Folder + "/MenuButton.prefab";
        const string CardPath = Folder + "/AnimalCard.prefab";
        const string SettingsPath = Folder + "/SettingsWindow.prefab";
        const string ServicesPath = Folder + "/MenuServices.prefab";
        public static readonly Vector2 ButtonSize = new Vector2(360f, 80f);
        public static readonly Vector2 CardSize = new Vector2(440f, 420f);
        static readonly Color DarkText = new Color(0.08f, 0.09f, 0.12f);

        public static GameObject LoadOrCreateButton(TMP_FontAsset font, Sprite frame)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ButtonPath);
            if (existing != null) return existing;
            GameObject root = Pressable("MenuButton", ButtonSize, UiFactory.ButtonFace, frame);
            TextMeshProUGUI label = UiFactory.Label(root.transform, "Label", "버튼", font, 34f, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, UiFactory.Text);
            Fill((RectTransform)label.transform);
            return Save(root, ButtonPath);
        }

        /// <summary>버튼 프리팹 하나를 끼워 넣고 이름·글자·자리만 바꾼다.</summary>
        public static Button PlaceButton(GameObject prefab, Transform parent, string name, string text, Vector2 position, Vector2 size)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            var rect = (RectTransform)go.transform;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            go.GetComponentInChildren<TMP_Text>().text = text;
            return go.GetComponent<Button>();
        }

        public static GameObject LoadOrCreateCard(TMP_FontAsset font, Sprite frame)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(CardPath);
            if (existing != null) return existing;
            GameObject root = Pressable("AnimalCard", CardSize, UiFactory.Panel, frame);
            Transform t = root.transform;
            var portrait = UiFactory.Box(t, "Portrait", new Vector2(-110f, 100f), new Vector2(192f, 192f), Color.white);
            portrait.raycastTarget = false;
            portrait.gameObject.AddComponent<PixelArtImage>();
            var name = Text(t, "Name", "이름", font, 36f, new Vector2(105f, 165f), new Vector2(230f, 44f), true);
            var badge = UiFactory.Box(t, "ElementBadge", new Vector2(60f, 115f), new Vector2(140f, 34f), Color.white);
            badge.raycastTarget = false;
            var element = UiFactory.Label(badge.transform, "Element", "속성", font, 22f, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, DarkText, true);
            Fill((RectTransform)element.transform);

            Transform playerOnly = UiFactory.Stretch(t, "PlayerOnly");
            Text(playerOnly, "HpLabel", "HP", font, 22f, new Vector2(20f, 70f), new Vector2(60f, 30f), false).color = UiFactory.SubText;
            var hp = Text(playerOnly, "Hp", "0", font, 28f, new Vector2(110f, 70f), new Vector2(120f, 34f), true);
            var skillName = Text(playerOnly, "SkillName", "고유 스킬", font, 24f, new Vector2(0f, -25f), new Vector2(400f, 32f), true);
            var skillLine = Text(playerOnly, "SkillLine", "한 줄 효과", font, 20f, new Vector2(0f, -68f), new Vector2(400f, 52f), false);
            var traitName = Text(playerOnly, "TraitName", "습성", font, 24f, new Vector2(0f, -112f), new Vector2(400f, 32f), true);
            var traitLine = Text(playerOnly, "TraitLine", "한 줄 효과", font, 20f, new Vector2(0f, -155f), new Vector2(400f, 52f), false);

            Transform enemyOnly = UiFactory.Stretch(t, "EnemyOnly");
            Text(enemyOnly, "StyleLabel", "적 성향", font, 32f, new Vector2(0f, -20f), new Vector2(400f, 44f), true).color = UiFactory.SubText;
            var style = Text(enemyOnly, "EnemyStyle", "성향", font, 40f, new Vector2(0f, -95f), new Vector2(400f, 100f), true);
            enemyOnly.gameObject.SetActive(false);

            GameObject selected = UiFactory.Frame(t, "SelectedBorder", frame, 0.375f, UiFactory.Highlight);   // 굵은 테두리(약 8px)
            selected.SetActive(false);
            // 번호는 그림 왼쪽 위 모서리에 붙인다(긴 이름과 겹치지 않게)
            var numberBadge = UiFactory.Box(t, "NumberBadge", new Vector2(-184f, 174f), new Vector2(64f, 64f), UiFactory.Highlight);
            numberBadge.raycastTarget = false;
            var number = UiFactory.Label(numberBadge.transform, "Number", "1", font, 40f, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center, DarkText, true);
            Fill((RectTransform)number.transform);
            numberBadge.gameObject.SetActive(false);

            var card = new SerializedObject(root.AddComponent<AnimalCard>());
            Set(card, "_portrait", portrait);
            Set(card, "_name", name);
            Set(card, "_elementBadge", badge);
            Set(card, "_element", element);
            Set(card, "_playerOnly", playerOnly.gameObject);
            Set(card, "_hp", hp);
            Set(card, "_skillName", skillName);
            Set(card, "_skillLine", skillLine);
            Set(card, "_traitName", traitName);
            Set(card, "_traitLine", traitLine);
            Set(card, "_selectedBorder", selected);
            Set(card, "_numberBadge", numberBadge.gameObject);
            Set(card, "_number", number);
            Set(card, "_enemyOnly", enemyOnly.gameObject);
            Set(card, "_enemyStyle", style);
            card.ApplyModifiedPropertiesWithoutUndo();
            return Save(root, CardPath);
        }

        public static GameObject LoadOrCreateServices(MenuData data, AudioMixerGroup sfx)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ServicesPath);
            if (existing != null) return existing;
            var root = new GameObject("MenuServices");
            var curtainObject = new GameObject("Curtain", typeof(RectTransform));
            curtainObject.transform.SetParent(root.transform, false);
            var canvas = curtainObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;                        // 모든 화면 위
            Scaler(curtainObject.AddComponent<CanvasScaler>());
            curtainObject.AddComponent<GraphicRaycaster>();
            var curtain = curtainObject.AddComponent<CanvasGroup>();
            UiFactory.Stretch(curtainObject.transform, "Black").gameObject.AddComponent<Image>().color = Color.black;

            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = sfx;
            var fader = new SerializedObject(root.AddComponent<SceneFader>());
            Set(fader, "_data", data);
            Set(fader, "_curtain", curtain);
            fader.ApplyModifiedPropertiesWithoutUndo();
            var click = new SerializedObject(root.AddComponent<ClickSound>());
            Set(click, "_data", data);
            click.ApplyModifiedPropertiesWithoutUndo();
            return Save(root, ServicesPath);
        }

        public static GameObject LoadOrCreateSettings(MenuData data, TMP_FontAsset font, GameObject button)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPath);
            return existing != null ? existing : Save(SettingsWindowLayout.Build(data, font, button), SettingsPath);
        }

        /// <summary>1920×1080 기준. 세 해상도가 모두 16:9라 같은 배치가 그대로 줄어든다.</summary>
        public static void Scaler(CanvasScaler scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        // 누를 수 있는 판: 바탕 + 버튼(색 바뀜은 바탕에만) + 마우스 올림 테두리. 선택 표시가 남지 않게 키보드 이동은 끈다
        static GameObject Pressable(string name, Vector2 size, Color face, Sprite frame)
        {
            var root = new GameObject(name, typeof(RectTransform));
            ((RectTransform)root.transform).sizeDelta = size;
            var image = root.AddComponent<Image>();
            image.color = face;
            var button = root.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);   // 업적처럼 누를 수 없는 버튼은 회색
            button.colors = colors;
            GameObject border = UiFactory.Frame(root.transform, "HoverBorder", frame, 1f, UiFactory.Highlight);   // 얇은 테두리(3px)
            border.SetActive(false);
            var hover = new SerializedObject(root.AddComponent<MenuButton>());
            Set(hover, "_hoverBorder", border);
            hover.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        static TextMeshProUGUI Text(Transform parent, string name, string text, TMP_FontAsset font, float size, Vector2 position, Vector2 box, bool bold) =>
            UiFactory.Label(parent, name, text, font, size, position, box, TextAlignmentOptions.TopLeft, UiFactory.Text, bold);

        public static void Fill(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
        }

        public static void Set(SerializedObject so, string field, Object value) => so.FindProperty(field).objectReferenceValue = value;

        static GameObject Save(GameObject root, string path)
        {
            EnemyTestPrefabBuilder.EnsureFolder(Folder);
            Debug.Log("[타이틀 화면] 새 프리팹: " + path);
            return EnemyTestPrefabBuilder.Save(root, path);
        }
    }
}
