using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>HUD 아래 왼쪽 부품을 만들고 StageHudParty 칸에 잇는다(에디터 전용): 파티 칸 3개 · 축복 판 · 음식 판(키 배지) · 버프 아이콘 줄 · 상태 한 줄.
    /// 칸 안 부품 자리는 시안의 조작 중 칸(284×186)에서 잰 값 × 0.8이고 칸 가운데 기준이다. 보통 칸은 이 묶음을 줄여 쓴다(HudPartySlotView).
    /// 칸 줄의 자리(왼쪽 아래 모서리·간격)는 StageHudParty가 매 프레임 정한다. 그 밖의 자리는 화면 왼쪽 아래에서 잰 거리.</summary>
    static class HudPartyLayout
    {
        public const string ControlsPath = "Assets/_Aniway/Scripts/Characters/Input/PlayerControls.inputactions";   // 읽기만 한다
        // 칸 안(조작 중 칸 가운데 기준)
        static readonly Vector2 BadgeAt = new Vector2(-76.8f, 44f), PortraitAt = new Vector2(-48f, 23.2f), TypeAt = new Vector2(76.8f, 36f);
        static readonly Vector2 NameAt = new Vector2(45f, -0.8f), NameBox = new Vector2(110f, 30f);
        const float HpY = -28f, HungerY = -47.2f, StatusY = -37.6f;
        const float BarTextSize = 17f;   // 막대 숫자(최소 14px보다 조금 크게). 보통 칸에서도 줄이지 않는다(HudPartySlotView)
        static readonly Color BarBack = new Color(0.1f, 0.06f, 0.05f, 0.95f);
        static readonly Color DarkBrown = new Color(0.25f, 0.13f, 0.05f);
        // 화면 왼쪽 아래 기준
        static readonly Vector2 FoodAt = new Vector2(163.2f, 237.6f);
        static readonly Vector2 FoodTextAt = new Vector2(-26f, 0f), FoodTextBox = new Vector2(104f, 30f);   // 음식 판 가운데 기준: x −78 ~ 26
        static readonly Vector2 FoodKeyAt = new Vector2(55.2f, 0f);   // 판 가운데 높이(시안은 4칸 위였지만 글자와 맞춤)
        // 상태 한 줄: 지금 동물의 작은 습성 아이콘 + 글자(습성 충전·보호막·무적) — 아이콘이 있어 스킬이 아니라 습성이라는 게 보인다
        static readonly Vector2 StatusIconAt = new Vector2(333f, 237.6f), StatusIconSize = new Vector2(26f, 26f);
        static readonly Vector2 StatusAt = new Vector2(600f, 237.6f), StatusBox = new Vector2(500f, 28f);
        static readonly Vector2 FirstBuffAt = new Vector2(52f, 290.4f);
        const float BuffSpacing = 46.4f;
        const int BuffSlots = 6, BlessingDots = 4;
        static readonly Vector2 SampleRowCorner = new Vector2(16f, 36.8f);
        const float SampleGap = 15f;

        public static void Build(Transform root, HudSkin skin, TMP_FontAsset font, Sprite square, AnimalCardData[] animals, SerializedObject party)
        {
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            var slots = new HudPartySlotView[3];
            for (int i = 0; i < slots.Length; i++) slots[i] = Slot(root, "PartySlot" + (i + 1), skin, font, square);
            var (plate, dots) = Blessing(root, skin, font);
            TMP_Text food = Food(root, skin, font, controls);
            TMP_Text status = UiFactory.Label(root, "Status", "", font, 18f, StatusAt, StatusBox, TextAlignmentOptions.Left, HudArt.TextWhite, true);
            status.fontSharedMaterial = UiAssetBuilder.LoadOrCreateOutlineMaterial(font);
            HudArt.Anchor(status.rectTransform, HudArt.BottomLeft);
            Image statusIcon = HudArt.Art(root, "StatusIcon", null, HudArt.BottomLeft, StatusIconAt, StatusIconSize);
            statusIcon.color = Color.white;
            statusIcon.preserveAspect = true;
            statusIcon.enabled = false;
            var buffs = new Image[BuffSlots];
            for (int i = 0; i < buffs.Length; i++)
            {
                Image frame = HudArt.Art(root, "Buff" + (i + 1), skin.BuffFrame, HudArt.BottomLeft, FirstBuffAt + new Vector2(0f, BuffSpacing * i), new Vector2(34f, 34f));
                buffs[i] = HudArt.Child(frame.transform, "Icon", null, Vector2.zero, new Vector2(24f, 24f));
                buffs[i].color = Color.white;
                buffs[i].preserveAspect = true;
                frame.gameObject.SetActive(false);   // 게임에서는 얻은 버프 수만큼 켜진다
            }

            UiPrefabBuilder.Set(party, "_skin", skin);
            BuffCardLayout.SetArray(party.FindProperty("_animals"), animals);
            BuffCardLayout.SetArray(party.FindProperty("_slots"), slots);
            UiPrefabBuilder.Set(party, "_blessingPlate", plate);
            UiPrefabBuilder.Set(party, "_food", food);
            UiPrefabBuilder.Set(party, "_status", status);
            UiPrefabBuilder.Set(party, "_statusIcon", statusIcon);
            BuffCardLayout.SetArray(party.FindProperty("_blessingDots"), dots);
            BuffCardLayout.SetArray(party.FindProperty("_buffIcons"), buffs);
            ShowSample(slots, plate, animals);
        }

        // 칸 하나: 칸 그림(뿌리) + 부품 묶음(Body, 조작 중 칸 크기) — 그림 · 번호 배지 · 속성 원 · 이름 · 막대 둘 · 어둡게 덮개 · 상태 글자 · 교대 대기 초
        static HudPartySlotView Slot(Transform root, string name, HudSkin skin, TMP_FontAsset font, Sprite square)
        {
            Vector2 active = HudArt.Size(skin.SlotActive, new Vector2(227f, 149f));
            Vector2 normal = HudArt.Size(skin.SlotNormal, new Vector2(190f, 125f));
            Image frame = HudArt.Art(root, name, skin.SlotNormal, HudArt.BottomLeft, Vector2.zero, normal);
            frame.rectTransform.pivot = Vector2.zero;   // 칸 줄은 왼쪽 아래 모서리로 놓는다
            RectTransform body = HudArt.Group(frame.transform, "Body", HudArt.Center, Vector2.zero, active);

            Image portrait = HudArt.Child(body, "Portrait", null, PortraitAt, new Vector2(92f, 82f));
            portrait.color = Color.white;
            Image badge = HudArt.Child(body, "Badge", skin.SlotNumber, BadgeAt, new Vector2(26f, 26f));
            TMP_Text number = HudArt.Text(badge.transform, "Number", "1", font, 18f, Vector2.zero, badge.rectTransform.sizeDelta, false);
            number.color = DarkBrown;
            Image type = HudArt.Child(body, "Type", skin.SlotType, TypeAt, new Vector2(48f, 49f));
            Image element = HudArt.Child(type.transform, "Element", null, Vector2.zero, new Vector2(32f, 32f));
            element.color = Color.white;
            element.preserveAspect = true;
            TMP_Text animalName = UiFactory.Label(body, "Name", "동물", font, 22f, NameAt, NameBox, TextAlignmentOptions.Left, HudArt.TextWhite, true);
            animalName.fontSharedMaterial = UiAssetBuilder.LoadOrCreateOutlineMaterial(font);
            animalName.enableAutoSizing = true;   // '큰길달리기새'처럼 긴 이름은 줄인다
            animalName.fontSizeMin = 14f;
            animalName.fontSizeMax = 22f;

            RectTransform bars = HudArt.Group(body, "Bars", HudArt.Center, Vector2.zero, active);
            var (hpFill, hpText) = Bar(bars, "Hp", HpY, skin.SlotHpBar, new Color(0.9f, 0.2f, 0.2f), HudArt.TextWhite, font, square);
            var (hungerFill, hungerText) = Bar(bars, "Hunger", HungerY, skin.SlotHungerBar, new Color(0.95f, 0.75f, 0.15f), DarkBrown, font, square);
            Image shade = UiFactory.Box(body, "Shade", Vector2.zero, Vector2.zero, Color.clear);
            shade.raycastTarget = false;
            UiPrefabBuilder.Fill(shade.rectTransform);
            TMP_Text status = HudArt.Text(body, "Status", "", font, 20f, new Vector2(0f, StatusY), new Vector2(200f, 28f), true);
            TMP_Text wait = HudArt.Text(body, "Wait", "", font, 22f, PortraitAt, new Vector2(100f, 32f), true);

            var view = frame.gameObject.AddComponent<HudPartySlotView>();
            var so = new SerializedObject(view);
            UiPrefabBuilder.Set(so, "_skin", skin);
            UiPrefabBuilder.Set(so, "_frame", frame);
            UiPrefabBuilder.Set(so, "_body", body);
            so.FindProperty("_activeSize").vector2Value = active;
            so.FindProperty("_normalSize").vector2Value = normal;
            UiPrefabBuilder.Set(so, "_number", number);
            UiPrefabBuilder.Set(so, "_name", animalName);
            UiPrefabBuilder.Set(so, "_hpText", hpText);
            UiPrefabBuilder.Set(so, "_hungerText", hungerText);
            UiPrefabBuilder.Set(so, "_status", status);
            UiPrefabBuilder.Set(so, "_wait", wait);
            UiPrefabBuilder.Set(so, "_portrait", portrait);
            UiPrefabBuilder.Set(so, "_element", element);
            UiPrefabBuilder.Set(so, "_hpFill", hpFill);
            UiPrefabBuilder.Set(so, "_hungerFill", hungerFill);
            UiPrefabBuilder.Set(so, "_shade", shade);
            UiPrefabBuilder.Set(so, "_bars", bars.gameObject);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // 막대: 어두운 빈 바탕 + 막대 그림(채우기 — fillAmount만큼 왼쪽부터) + 가운데 숫자
        static (Image fill, TMP_Text text) Bar(Transform parent, string name, float y, Sprite art, Color fallback, Color textColor, TMP_FontAsset font, Sprite square)
        {
            Vector2 size = HudArt.Size(art, new Vector2(187f, 16f));
            Image back = UiFactory.Box(parent, name, new Vector2(0f, y), size, BarBack);
            back.raycastTarget = false;
            Image fill = HudArt.Filled(HudArt.Child(back.transform, "Fill", art, Vector2.zero, size), square, fallback);
            TMP_Text text = HudArt.Text(back.transform, "Text", "80/80", font, BarTextSize, Vector2.zero, new Vector2(size.x, 24f), true);
            text.color = textColor;
            return (fill, text);
        }

        // 축복 판: '축복' 글자 + 점(최대 개수만큼, 가진 만큼 켜진 그림). 자리는 StageHudParty가 마지막 칸 뒤로 옮긴다
        static (RectTransform plate, Image[] dots) Blessing(Transform root, HudSkin skin, TMP_FontAsset font)
        {
            Image plate = HudArt.Art(root, "Blessings", skin.BlessingPlate, HudArt.BottomLeft, Vector2.zero, new Vector2(61f, 67f));
            plate.rectTransform.pivot = Vector2.zero;
            HudArt.Text(plate.transform, "Title", "축복", font, 14f, new Vector2(0f, 17.6f), new Vector2(56f, 20f), false);
            var dots = new Image[BlessingDots];
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i] = HudArt.Child(plate.transform, "Dot" + (i + 1), skin.BlessingOff, new Vector2(i * 20.8f, -11.2f), new Vector2(20f, 20f));
                dots[i].gameObject.SetActive(i < 2);
            }
            return (plate.rectTransform, dots);
        }

        // 음식 판: 아이콘 + '음식 6/10' + 키 배지(입력 설정의 키 이름)
        static TMP_Text Food(Transform root, HudSkin skin, TMP_FontAsset font, InputActionAsset controls)
        {
            Image plate = HudArt.Art(root, "Food", skin.FoodPlate, HudArt.BottomLeft, FoodAt, new Vector2(290f, 50f));
            HudArt.Child(plate.transform, "Icon", skin.FoodIcon, new Vector2(-100.8f, 0.8f), new Vector2(32f, 28f));
            // 글자는 아이콘 바로 뒤에서 왼쪽 맞춤, 배지는 가장 긴 글('음식 10/10' 약 100px) 뒤 고정 자리 → 숫자가 늘어도 배지와 겹치지 않는다
            TMP_Text label = UiFactory.Label(plate.transform, "Label", "음식 0/10", font, 20f, FoodTextAt, FoodTextBox, TextAlignmentOptions.Left, HudArt.TextWhite, true);
            label.fontSharedMaterial = UiAssetBuilder.LoadOrCreateOutlineMaterial(font);
            label.enableAutoSizing = true;   // 그래도 넘치면 16까지 줄인다
            label.fontSizeMin = 16f;
            label.fontSizeMax = 20f;
            Image key = HudArt.Child(plate.transform, "Key", skin.FoodKey, FoodKeyAt, new Vector2(46f, 28f));
            KeyBadge(key, font, controls, "Player/EatFood", 16f, null);
            return label;
        }

        /// <summary>키 배지 글자(HudKeyLabel): 입력 설정에서 action의 키 이름을 읽어 보인다. mouseIcon이 있으면 마우스 버튼일 때 그 그림을 켠다.</summary>
        public static void KeyBadge(Image badge, TMP_FontAsset font, InputActionAsset controls, string action, float size, GameObject mouseIcon)
        {
            // 처음 글자도 입력 설정에서 읽어 둔다(프리팹에서 보이게). 게임에서는 키를 바꾸면 HudKeyLabel이 다시 쓴다
            string path = HudKeyLabel.BindingPath(controls, action);
            bool mouse = HudKeyLabel.UsesRightMouseIcon(path) && mouseIcon != null;
            TMP_Text text = HudArt.Text(badge.transform, "Key", mouse ? "" : HudKeyLabel.KeyName(path), font, size, Vector2.zero, badge.rectTransform.sizeDelta, false);
            if (mouseIcon != null) mouseIcon.SetActive(mouse);
            text.color = DarkBrown;
            var label = new SerializedObject(badge.gameObject.AddComponent<HudKeyLabel>());
            UiPrefabBuilder.Set(label, "_controls", controls);
            label.FindProperty("_action").stringValue = action;
            UiPrefabBuilder.Set(label, "_label", text);
            UiPrefabBuilder.Set(label, "_mouseIcon", mouseIcon);
            label.ApplyModifiedPropertiesWithoutUndo();
        }

        // 프리팹에서 보이는 처음 모습(시안처럼): 큰길달리기새(조작 중)·여우·코브라. 게임에서는 첫 프레임에 실제 파티로 바뀐다
        static void ShowSample(HudPartySlotView[] slots, RectTransform plate, AnimalCardData[] animals)
        {
            string[] ids = { "Roadrunner", "Fox", "Cobra" };
            float x = SampleRowCorner.x;
            for (int i = 0; i < slots.Length; i++)
            {
                AnimalCardData card = System.Array.Find(animals, c => c != null && c.Animal != null && c.Animal.AnimalId == ids[i]);
                slots[i].Show(i, card != null ? new PlayerAnimalState(card.Animal) : null, card, i == 0, 0f);
                slots[i].Rect.anchoredPosition = new Vector2(x, SampleRowCorner.y);
                x += slots[i].Rect.sizeDelta.x + SampleGap;
            }
            plate.anchoredPosition = new Vector2(x, SampleRowCorner.y);
        }
    }
}
