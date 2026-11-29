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
        public static readonly Vector2 CardSize = new Vector2(440f, 269f);   // 가로 카드: 카드 그림(547×334)과 같은 비율
        const float ContentRight = 196f;   // 카드 글자의 오른쪽 끝(카드 가운데 기준). 카드 틀 오른쪽 금테(약 208) 안쪽에 12칸 여백
        static readonly Color NumberCream = new Color(1f, 0.93f, 0.78f);     // 번호 글자(크림색, 어두운 외곽선)
        static readonly Color HoverGlow = new Color(1f, 1f, 1f, 0.12f);      // 마우스를 올리면 카드 모양 흰 그림을 이만큼 덮어 살짝 밝게(시험값)
        static readonly Color CardName = new Color(0.98f, 0.86f, 0.55f);    // 이름·기본공격(연한 금색)
        static readonly Color CardSkill = new Color(1f, 0.6f, 0.25f);       // '스킬'(주황)
        static readonly Color CardTrait = new Color(0.45f, 0.85f, 1f);      // '습성'(하늘)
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
            return existing != null ? existing : Save(BuildCard(font, frame, MenuSkinLoader.LoadOrCreate()), CardPath);
        }

        /// <summary>카드 프리팹을 지금 배치로 다시 만들어 같은 경로에 덮어쓴다(메뉴 '시작 화면 디자인 입히기'). 씬의 카드 연결은 그대로다.</summary>
        public static GameObject RebuildCard(TMP_FontAsset font, Sprite frame, MenuSkin skin) => Save(BuildCard(font, frame, skin), CardPath);

        // 가로 카드(피그마 '동물 카드 컴포넌트', 440×269): 왼쪽 위 그림, 오른쪽 이름·'HP · 이동 · 속성 아이콘', 아래 기본공격·스킬·습성.
        // 카드 그림(MenuSkin)이 있으면 평소·고른 카드 그림과 번호 배지 그림을 쓰고, 없으면 상자·노란 테두리로 그린다
        static GameObject BuildCard(TMP_FontAsset font, Sprite frame, MenuSkin skin)
        {
            GameObject root = Pressable("AnimalCard", CardSize, UiFactory.Panel, frame);
            Transform t = root.transform;
            GameObject selected = CardFrames(root, frame, skin);
            // 그림은 왼쪽 위에 크게. 크기는 카드가 그림마다 정한다(그림 1px = 카드 3칸) → 카드와 같이 줄고 는다
            var portrait = UiFactory.Box(t, "Portrait", new Vector2(-120f, 48f), new Vector2(144f, 144f), Color.white);
            portrait.raycastTarget = false;
            // 오른쪽 칸: 이름 · 'HP · 이동 · 속성 아이콘' · 기본공격(피그마처럼 그림 옆, 길면 두 줄)
            var name = Row(t, "Name", "이름", font, 34f, -30f, 100f, ContentRight + 30f, CardName, true);
            var stats = Row(t, "Stats", "HP · 이동 · 속성", font, 18f, -30f, 66f, ContentRight + 30f - 40f, UiFactory.Text, false);   // 오른쪽 40칸은 아이콘(간격 6 + 폭 최대 34) 자리
            var icon = UiFactory.Box(t, "ElementIcon", new Vector2(190f, 66f), new Vector2(28f, 28f), Color.white);   // 자리는 카드가 글자 끝에 맞춘다
            icon.raycastTarget = false;
            icon.gameObject.SetActive(false);

            Transform playerOnly = UiFactory.Stretch(t, "PlayerOnly");
            var basic = UiFactory.Label(playerOnly, "BasicLine", "기본공격", font, 16f, new Vector2((-30f + ContentRight) * 0.5f, 50f - 27f), new Vector2(ContentRight + 30f, 54f),
                TextAlignmentOptions.TopLeft, UiFactory.Text);
            basic.textWrappingMode = TextWrappingModes.Normal;   // 넘치면 다음 줄로
            basic.enableAutoSizing = true;     // 세 줄이 되면 조금 줄여 두 줄 안에
            basic.fontSizeMin = 12f;
            basic.fontSizeMax = 16f;
            // 아래 칸(카드 너비 전체): 스킬 · 습성
            var skillLabel = Row(playerOnly, "SkillLabel", "스킬", font, 17f, -192f, -38f, 44f, CardSkill, true);
            var skillName = Row(playerOnly, "SkillName", "고유 스킬", font, 17f, -144f, -38f, ContentRight + 144f, UiFactory.Text, true);
            var skillLine = Row(playerOnly, "SkillLine", "한 줄 효과", font, 15f, -192f, -60f, ContentRight + 192f, UiFactory.SubText, false);
            var traitLabel = Row(playerOnly, "TraitLabel", "습성", font, 17f, -192f, -84f, 44f, CardTrait, true);
            var traitName = Row(playerOnly, "TraitName", "습성", font, 17f, -144f, -84f, ContentRight + 144f, UiFactory.Text, true);
            var traitLine = Row(playerOnly, "TraitLine", "한 줄 효과", font, 15f, -192f, -106f, ContentRight + 192f, UiFactory.SubText, false);

            Transform enemyOnly = UiFactory.Stretch(t, "EnemyOnly");
            Row(enemyOnly, "StyleLabel", "적 성향", font, 22f, -192f, -46f, ContentRight + 192f, UiFactory.SubText, true);
            var style = Row(enemyOnly, "EnemyStyle", "성향", font, 28f, -192f, -86f, ContentRight + 192f, UiFactory.Text, true);
            enemyOnly.gameObject.SetActive(false);

            var (numberBadge, number) = Badge(t, font, skin);

            var card = new SerializedObject(root.AddComponent<AnimalCard>());
            Set(card, "_portrait", portrait);
            Set(card, "_corruptedFrame", skin.CardCorrupted);
            var cardButton = root.GetComponent<Button>();
            var colors = cardButton.colors;
            colors.disabledColor = Color.white;
            cardButton.colors = colors;
            Set(card, "_name", name);
            Set(card, "_stats", stats);
            Set(card, "_elementIcon", icon);
            Set(card, "_playerOnly", playerOnly.gameObject);
            Set(card, "_basicLine", basic);
            Set(card, "_skillLabel", skillLabel);
            Set(card, "_skillName", skillName);
            Set(card, "_skillLine", skillLine);
            Set(card, "_traitLabel", traitLabel);
            Set(card, "_traitName", traitName);
            Set(card, "_traitLine", traitLine);
            Set(card, "_selectedBorder", selected);
            Set(card, "_numberBadge", numberBadge);
            Set(card, "_number", number);
            Set(card, "_enemyOnly", enemyOnly.gameObject);
            Set(card, "_enemyStyle", style);
            card.FindProperty("_basicLabelColor").colorValue = CardName;
            card.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        // 카드 바탕과 '고른 카드' 표시. 그림이 있으면: 바탕 = 평소 그림, 고르면 금색 틀 그림을 바탕 바로 위(글자 뒤)에 덮는다,
        // 마우스를 올리면(MenuButton의 HoverBorder) 카드 모양 그대로의 흰 그림(card_hover)을 살짝 덮어 카드 그림만 밝게(투명한 모서리는 그대로).
        // 그림이 없으면: 상자 + 굵은 노란 테두리
        static GameObject CardFrames(GameObject root, Sprite frame, MenuSkin skin)
        {
            Transform t = root.transform;
            Transform hover = t.Find("HoverBorder");
            if (skin.CardNormal == null || skin.CardSelected == null)
            {
                GameObject border = UiFactory.Frame(t, "SelectedBorder", frame, 0.375f, UiFactory.Highlight);   // 굵은 테두리(약 8px)
                border.SetActive(false);
                return border;
            }
            var face = root.GetComponent<Image>();
            face.sprite = skin.CardNormal;
            face.color = Color.white;
            Image picked = UiFactory.Stretch(t, "SelectedBorder").gameObject.AddComponent<Image>();
            picked.sprite = skin.CardSelected;
            picked.raycastTarget = false;
            picked.transform.SetSiblingIndex(0);
            picked.gameObject.SetActive(false);
            var glow = hover.GetComponent<Image>();
            glow.sprite = skin.CardHover;   // 비어 있으면 직사각형으로 덮는다
            glow.type = Image.Type.Simple;
            glow.color = HoverGlow;
            hover.SetSiblingIndex(1);
            return picked.gameObject;
        }

        // 고른 번호 배지: 그림이 있으면 badge 그림 + 크림색 숫자(어두운 외곽선), 없으면 노란 네모 + 검은 숫자
        static (GameObject badge, TMP_Text number) Badge(Transform card, TMP_FontAsset font, MenuSkin skin)
        {
            bool art = skin.CardBadge != null;
            var badge = UiFactory.Box(card, "NumberBadge", art ? new Vector2(-192f, 106f) : new Vector2(-196f, 112f),
                art ? new Vector2(52f, 52f) : new Vector2(40f, 40f), art ? Color.white : UiFactory.Highlight);
            badge.sprite = skin.CardBadge;
            badge.raycastTarget = false;
            var number = UiFactory.Label(badge.transform, "Number", "1", font, art ? 30f : 28f, Vector2.zero, Vector2.zero,
                TextAlignmentOptions.Center, art ? NumberCream : DarkText, true);
            if (art) number.fontSharedMaterial = UiAssetBuilder.LoadOrCreateOutlineMaterial(font);
            Fill((RectTransform)number.transform);
            badge.gameObject.SetActive(false);
            return (badge.gameObject, number);
        }

        // 한 줄 글자: 왼쪽 끝 x(left)·가운데 y 기준, 왼쪽 맞춤. 길면 작게 줄여 한 줄에 넣는다
        static TextMeshProUGUI Row(Transform parent, string name, string text, TMP_FontAsset font, float size, float left, float y, float width, Color color, bool bold)
        {
            var label = UiFactory.Label(parent, name, text, font, size, new Vector2(left + width * 0.5f, y), new Vector2(width, size * 1.5f),
                TextAlignmentOptions.MidlineLeft, color, bold);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = Mathf.Round(size * 0.75f);
            label.fontSizeMax = size;
            return label;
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

        public static GameObject LoadOrCreateSettings(MenuData data, TMP_FontAsset font)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(SettingsPath);
            return existing != null ? existing : Save(SettingsWindowLayout.Build(data, font, MenuSkinLoader.LoadOrCreate()), SettingsPath);
        }

        /// <summary>설정 창 프리팹을 지금 배치·그림으로 다시 만들어 같은 경로에 덮어쓴다(메뉴 '시작 화면 디자인 입히기'). 씬의 설정 창 연결은 그대로다.</summary>
        public static GameObject RebuildSettings(MenuData data, TMP_FontAsset font, MenuSkin skin) => Save(SettingsWindowLayout.Build(data, font, skin), SettingsPath);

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
