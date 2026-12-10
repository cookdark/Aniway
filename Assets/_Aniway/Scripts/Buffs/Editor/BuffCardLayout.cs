using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;

namespace AniWay
{
    /// <summary>버프 카드 한 장의 배치를 만든다(프리팹 저장은 BuffPanelBuilder). 에디터 전용.
    /// 카드 그림(buff_card_normal, 505×449)을 피그마 완성 화면 크기(1.45배)로 쓰고, 그림 속 아이콘 액자·분류 알약·구분선·추천 알약 자리에 맞춰
    /// 아이콘과 글자(이름·분류·설명·'추천')와 추천 동물 액자를 올린다. 자리는 그림에서 잰 px(그림 가운데 기준, 위가 +)에 1.45를 곱한다.
    /// 그림이 없으면 상자와 노란 테두리로 그린다.</summary>
    static class BuffCardLayout
    {
        public const float CardScale = 1.45f;   // 받은 그림 → 피그마 완성 화면 크기(카드 금테 485 → 704)
        // 그림 속 자리(px, 카드 그림 가운데 기준)
        static readonly Vector2 IconCenter = new Vector2(-126f, 96f);        // 아이콘 액자(안쪽 약 131)
        const float IconBox = 124f;                                          // 아이콘을 넣을 칸(액자 안쪽보다 조금 작게)
        const float NameLeft = -26.5f, NameY = 137.5f, NameWidth = 245f;     // 이름: 분류 알약 왼쪽 끝에 맞춰 왼쪽 정렬
        static readonly Vector2 CategoryCenter = new Vector2(46f, 91.5f);    // 분류 알약 146×37
        static readonly Vector2 CategorySize = new Vector2(140f, 34f);
        static readonly Vector2 DescriptionCenter = new Vector2(13.5f, -8f); // 아이콘 액자 아래 ~ 구분선 위
        static readonly Vector2 DescriptionSize = new Vector2(408f, 51f);
        static readonly Vector2 RecommendCenter = new Vector2(-151f, -63f);  // '추천' 알약 90×36
        static readonly Vector2 RecommendSize = new Vector2(86f, 33f);
        static readonly Vector2 RecommendRow = new Vector2(4.5f, -140f);     // 추천 동물 액자 줄(금테 가운데 x)
        // 고른 카드 그림: 금테가 평소 그림 금테(485×420)와 겹치게 0.966배로 줄이고 이만큼(px) 옮긴다
        const float SelectedScale = 0.966f;
        static readonly Vector2 SelectedOffset = new Vector2(8.85f, 6.35f);

        const float RecommendFrameSize = 128f;   // 추천 액자(rec_frame 227 → 피그마 약 117의 금테)
        const float RecommendGap = 24f;
        const int RecommendSlots = 3;            // 추천 동물 최대 수(초안 표에서 가장 많은 것이 3)
        static readonly Vector2 PlaceholderSize = new Vector2(732f, 651f);
        static readonly Color ButtonRest = new Color(0.88f, 0.88f, 0.88f);   // 평소는 살짝 어둡게 → 마우스를 올리면 원래 밝기
        static readonly Color DescriptionColor = new Color(0.96f, 0.92f, 0.84f);

        public static GameObject Build(TMP_FontAsset font, Sprite frame, MenuSkin skin)
        {
            bool art = skin.BuffCardNormal != null && skin.BuffCardSelected != null;
            var root = new GameObject("BuffCard", typeof(RectTransform));
            ((RectTransform)root.transform).sizeDelta = art ? TitleScreenLayout.NativeSize(skin.BuffCardNormal) * CardScale : PlaceholderSize;
            Image face = root.AddComponent<Image>();
            face.sprite = art ? skin.BuffCardNormal : null;
            face.color = art ? Color.white : UiFactory.Panel;
            Button button = Pressable(root, face);
            Transform t = root.transform;

            GameObject selected = SelectedLook(t, frame, skin, art);
            Image icon = UiFactory.Box(t, "Icon", At(IconCenter), Vector2.one * IconBox * CardScale, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            TMP_Text name = Text(t, "Name", "버프 이름", font, 40f, true, new Vector2(NameLeft + NameWidth / 2f, NameY), new Vector2(NameWidth, 40f), TextAlignmentOptions.Left, UiFactory.Text);
            TMP_Text category = Text(t, "Category", "분류", font, 28f, true, CategoryCenter, CategorySize, TextAlignmentOptions.Center, UiFactory.Text);
            TMP_Text description = Text(t, "Description", "효과 +20%", font, 26f, false, DescriptionCenter, DescriptionSize, TextAlignmentOptions.Left, DescriptionColor);
            description.textWrappingMode = TextWrappingModes.Normal;
            Text(t, "RecommendLabel", "추천", font, 26f, true, RecommendCenter, RecommendSize, TextAlignmentOptions.Center, UiFactory.Text);
            var (slots, portraits) = RecommendFrames(t, frame, skin);

            var view = new SerializedObject(root.AddComponent<BuffCard>());
            UiPrefabBuilder.Set(view, "_icon", icon);
            UiPrefabBuilder.Set(view, "_name", name);
            UiPrefabBuilder.Set(view, "_category", category);
            UiPrefabBuilder.Set(view, "_description", description);
            UiPrefabBuilder.Set(view, "_selectedLook", selected);
            SetArray(view.FindProperty("_recommendSlots"), slots);
            SetArray(view.FindProperty("_recommendPortraits"), portraits);
            view.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        // 그림 px 자리 → 카드 안 자리(1.45배)
        static Vector2 At(Vector2 artPixels) => artPixels * CardScale;

        // 카드 전체가 버튼: 평소 88% 밝기 → 마우스를 올리면 100%(색 곱하기). MenuButton은 클릭 소리·선택 표시 지우기
        static Button Pressable(GameObject root, Image face)
        {
            var button = root.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonRest;
            colors.selectedColor = ButtonRest;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            button.colors = colors;
            root.AddComponent<MenuButton>();
            return button;
        }

        // 고른 모양: 밝은 테 그림을 평소 그림 바로 위(글자 뒤)에 겹친다. 그림이 없으면 굵은 노란 테두리
        static GameObject SelectedLook(Transform card, Sprite frame, MenuSkin skin, bool art)
        {
            GameObject look;
            if (art)
            {
                Vector2 size = TitleScreenLayout.NativeSize(skin.BuffCardSelected) * SelectedScale * CardScale;
                Image image = UiFactory.Box(card, "SelectedLook", At(SelectedOffset), size, Color.white);
                image.sprite = skin.BuffCardSelected;
                image.raycastTarget = false;
                look = image.gameObject;
            }
            else look = UiFactory.Frame(card, "SelectedLook", frame, 0.375f, UiFactory.Highlight);
            look.transform.SetSiblingIndex(0);
            look.SetActive(false);
            return look;
        }

        // 추천 동물 액자 3칸을 가로 줄 세우기로: 꺼진 칸은 줄에서 빠져서, 보이는 액자만 카드 가운데로 모인다
        static (GameObject[] slots, Image[] portraits) RecommendFrames(Transform card, Sprite frame, MenuSkin skin)
        {
            RectTransform row = UiFactory.Rect(card, "Recommended", At(RecommendRow), new Vector2(600f, RecommendFrameSize));
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = RecommendGap;
            layout.childControlWidth = layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            var slots = new GameObject[RecommendSlots];
            var portraits = new Image[RecommendSlots];
            for (int i = 0; i < RecommendSlots; i++)
            {
                Image slot = UiFactory.Box(row, "Frame" + i, Vector2.zero, Vector2.one * RecommendFrameSize, Color.white);
                slot.raycastTarget = false;
                slot.sprite = skin.RecommendFrame;
                if (skin.RecommendFrame == null)
                {
                    slot.color = new Color(0f, 0f, 0f, 0.3f);
                    UiFactory.Frame(slot.transform, "Border", frame, 1f, UiFactory.Highlight);
                }
                portraits[i] = UiFactory.Box(slot.transform, "Portrait", Vector2.zero, new Vector2(108f, 96f), Color.white);
                portraits[i].raycastTarget = false;
                slots[i] = slot.gameObject;
            }
            return (slots, portraits);
        }

        static TMP_Text Text(Transform parent, string name, string text, TMP_FontAsset font, float size, bool bold, Vector2 artCenter, Vector2 artSize,
            TextAlignmentOptions align, Color color)
        {
            TextMeshProUGUI label = UiFactory.Label(parent, name, text, font, size, At(artCenter), artSize * CardScale, align, color, bold);
            label.enableAutoSizing = true;   // 긴 이름·설명은 글자를 줄여 칸 안에(최소 75%)
            label.fontSizeMax = size;
            label.fontSizeMin = Mathf.Round(size * 0.75f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return label;
        }

        public static void SetArray(SerializedProperty list, Object[] values)
        {
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
