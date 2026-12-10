using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>HUD 오른쪽 아래 부품을 만들고 StageHudParty 칸에 잇는다(에디터 전용):
    /// 습성 칸 2개 · 대시 원(+ '대시' 이름판 · 대시 키 배지) · 큰 스킬 원(+ 속성 배지 · '스킬' 이름판 · 마우스 배지) · 보조 스킬 원 2개(앞 + Q 배지, 뒤는 작고 흐리게).
    /// 자리는 시안(보스방)에서 잰 거리 × 0.8이고 화면 오른쪽 아래 기준이다(왼쪽은 −, 위는 +). 원 안 그림 크기 = 테두리 구멍 지름.</summary>
    static class HudSkillLayout
    {
        static readonly Vector2[] HabitAt = { new Vector2(-634.4f, 78.4f), new Vector2(-506.4f, 78.4f) };
        const float HabitIcon = 64f;
        static readonly Vector2 DashAt = new Vector2(-310.4f, 142.4f), DashPlateAt = new Vector2(-309.6f, 75.2f), DashKeyAt = new Vector2(-309.6f, 49.6f);
        static readonly Vector2 SkillAt = new Vector2(-120.8f, 158.4f), SkillPlateAt = new Vector2(-120f, 75.2f), SkillKeyAt = new Vector2(-120.8f, 49.6f);
        const float SkillHole = 120f, SmallHole = 73.6f;   // 테두리 구멍 지름: 시안 150·92px × 0.8
        static readonly Vector2 ElementBadgeAt = new Vector2(58f, 58f);   // 큰 원 가운데 기준, 테두리 오른쪽 위
        static readonly Vector2 FrontAt = new Vector2(-119.2f, 303.2f), FrontKeyAt = new Vector2(-154.4f, 334.4f);
        static readonly Vector2 BackAt = new Vector2(-55.2f, 296f);
        const float BackScale = 0.65f, BackAlpha = 0.55f;   // 뒤쪽 보조 원: 시안 크기, 흐리게(시험값)
        static readonly Color CooldownShade = new Color(0f, 0f, 0f, 0.7f);
        static readonly Color DarkBrown = new Color(0.25f, 0.13f, 0.05f);

        public static void Build(Transform root, HudSkin skin, TMP_FontAsset font, InputActionAsset controls, ElementPalette palette, AnimalCardData[] animals, SerializedObject party)
        {
            var habits = new Image[HabitAt.Length];
            for (int i = 0; i < habits.Length; i++)
            {
                Image slot = HudArt.Art(root, "Habit" + (i + 1), skin.HabitSlot, HudArt.BottomRight, HabitAt[i], new Vector2(89f, 89f));
                habits[i] = HudArt.Child(slot.transform, "Icon", null, Vector2.zero, new Vector2(HabitIcon, HabitIcon));
                habits[i].color = Color.white;
                habits[i].preserveAspect = true;
                habits[i].enabled = false;
                slot.gameObject.SetActive(false);
            }

            var (dash, _) = Circle(root, "Dash", DashAt, HudArt.Size(skin.Dash, new Vector2(126f, 124f)), null, Vector2.zero, null, null, 26f, font);
            Plate(root, "DashName", skin.DashNamePlate, DashPlateAt, new Vector2(112f, 42f), "대시", font);
            Badge(root, "DashKey", skin.KeyBadgeWide, DashKeyAt, new Vector2(86f, 28f), font, controls, "Player/Dash", null);

            // 뒤쪽 보조 원을 먼저 만들어 앞쪽 원 뒤에 그려지게 한다
            var (back, _) = Circle(root, "NextSkill2", BackAt, Vector2.one * SmallHole, skin.RingSmall, new Vector2(98f, 98f), null, null, 20f, font);
            back.transform.localScale = new Vector3(BackScale, BackScale, 1f);
            back.gameObject.AddComponent<CanvasGroup>().alpha = BackAlpha;
            var (front, _) = Circle(root, "NextSkill1", FrontAt, Vector2.one * SmallHole, skin.RingSmall, new Vector2(98f, 98f), null, null, 22f, font);
            // Q 배지는 앞 원의 자식 → 보조 스킬이 없어 앞 원이 꺼지면 같이 숨는다
            Image cycleKey = HudArt.Child(front.transform, "Key", skin.KeyBadgeSmall, FrontKeyAt - FrontAt, new Vector2(41f, 25f));
            HudPartyLayout.KeyBadge(cycleKey, font, controls, "Player/CycleSkill", 14f, null);

            Vector2 ringSize = HudArt.Size(skin.SkillRing, new Vector2(157f, 160f));
            var (main, ring) = Circle(root, "Skill", SkillAt, Vector2.one * SkillHole, skin.SkillRing, ringSize, skin.SkillRingEmpty, skin.SkillLock, 30f, font);
            Image badge = HudArt.Child(main.transform, "Element", skin.SlotType, ElementBadgeAt, new Vector2(48f, 49f));
            Image element = HudArt.Child(badge.transform, "Icon", null, Vector2.zero, new Vector2(32f, 32f));
            element.color = Color.white;
            element.preserveAspect = true;
            Plate(root, "SkillName", skin.SkillNamePlate, SkillPlateAt, new Vector2(130f, 47f), "스킬", font);
            Image mouseBadge = HudArt.Art(root, "SkillKey", skin.KeyBadgeSmall, HudArt.BottomRight, SkillKeyAt, new Vector2(41f, 25f));
            Image mouse = HudArt.Child(mouseBadge.transform, "Mouse", skin.KeyMouse, Vector2.zero, new Vector2(12f, 16f));
            mouse.preserveAspect = true;
            HudPartyLayout.KeyBadge(mouseBadge, font, controls, "Player/Skill", 14f, mouse.gameObject);

            BuffCardLayout.SetArray(party.FindProperty("_habitIcons"), habits);
            UiPrefabBuilder.Set(party, "_dashSlot", dash);
            UiPrefabBuilder.Set(party, "_mainSkill", main);
            BuffCardLayout.SetArray(party.FindProperty("_nextSkills"), new Object[] { front, back });
            UiPrefabBuilder.Set(party, "_skillRing", ring);
            UiPrefabBuilder.Set(party, "_skillElement", element);
            UiPrefabBuilder.Set(party, "_palette", palette);
            ShowSample(skin, animals, dash, main, front, back, element);
        }

        // 원 하나: 그림 + 재사용 대기 덮개(같은 그림을 어둡게, 원형 채우기) + (자물쇠) + (테두리) + 남은 초. 그림 칸은 테두리 구멍 크기
        static (HudSkillSlotView view, Image ring) Circle(Transform root, string name, Vector2 at, Vector2 iconSize, Sprite ringArt, Vector2 ringSize,
            Sprite ringEmpty, Sprite lockArt, float secondsSize, TMP_FontAsset font)
        {
            RectTransform group = HudArt.Group(root, name, HudArt.BottomRight, at, ringArt != null ? ringSize : iconSize);
            Image icon = HudArt.Child(group, "Icon", null, Vector2.zero, iconSize);
            icon.color = Color.white;
            Image cooldown = HudArt.Child(group, "Cooldown", null, Vector2.zero, iconSize);
            cooldown.color = CooldownShade;
            cooldown.type = Image.Type.Filled;
            cooldown.fillMethod = Image.FillMethod.Radial360;
            cooldown.fillOrigin = (int)Image.Origin360.Top;
            cooldown.fillClockwise = false;   // 어두운 부분이 줄어들며 밝은 부분이 12시부터 시계 방향으로 넓어진다
            GameObject locked = null;
            if (lockArt != null)
            {
                locked = HudArt.Child(group, "Lock", lockArt, Vector2.zero, ringSize).gameObject;
                locked.SetActive(false);
            }
            Image ring = ringArt != null ? HudArt.Child(group, "Ring", ringArt, Vector2.zero, ringSize) : null;
            TMP_Text seconds = HudArt.Text(group, "Seconds", "", font, secondsSize, Vector2.zero, new Vector2(iconSize.x, 40f), true);
            seconds.enableAutoSizing = true;   // '포만감 부족'처럼 긴 글은 원 안에 들어가게 줄인다
            seconds.fontSizeMin = 12f;
            seconds.fontSizeMax = secondsSize;

            var view = group.gameObject.AddComponent<HudSkillSlotView>();
            var so = new SerializedObject(view);
            UiPrefabBuilder.Set(so, "_icon", icon);
            UiPrefabBuilder.Set(so, "_cooldown", cooldown);
            UiPrefabBuilder.Set(so, "_seconds", seconds);
            UiPrefabBuilder.Set(so, "_lock", locked);
            UiPrefabBuilder.Set(so, "_ring", ring);
            UiPrefabBuilder.Set(so, "_ringFull", ringArt);
            UiPrefabBuilder.Set(so, "_ringEmpty", ringEmpty);
            so.ApplyModifiedPropertiesWithoutUndo();
            return (view, ring);
        }

        // 이름판: 판 그림 + 가운데 글자(시안대로 '스킬'·'대시')
        static void Plate(Transform root, string name, Sprite art, Vector2 at, Vector2 fallback, string text, TMP_FontAsset font)
        {
            Image plate = HudArt.Art(root, name, art, HudArt.BottomRight, at, fallback);
            HudArt.Text(plate.transform, "Label", text, font, 20f, Vector2.zero, plate.rectTransform.sizeDelta, true);
        }

        static void Badge(Transform root, string name, Sprite art, Vector2 at, Vector2 fallback, TMP_FontAsset font, InputActionAsset controls, string action, GameObject mouse)
        {
            Image badge = HudArt.Art(root, name, art, HudArt.BottomRight, at, fallback);
            HudPartyLayout.KeyBadge(badge, font, controls, action, 14f, mouse);
        }

        // 프리팹에서 보이는 처음 모습: 큰 원 = 큰길달리기새 스킬(바람 배지), 보조 = 여우·코브라 스킬. 게임에서는 첫 프레임에 실제 스킬로 바뀐다
        static void ShowSample(HudSkin skin, AnimalCardData[] animals, HudSkillSlotView dash, HudSkillSlotView main, HudSkillSlotView front, HudSkillSlotView back, Image element)
        {
            Sprite Round(string id)
            {
                AnimalCardData card = System.Array.Find(animals, c => c != null && c.Animal != null && c.Animal.AnimalId == id);
                return card != null ? card.SkillRound : null;
            }
            dash.Show(skin.Dash, 0f, false, false);
            main.Show(Round("Roadrunner"), 0f, false, false);
            front.Show(Round("Fox"), 0f, false, false);
            back.Show(Round("Cobra"), 0f, false, false);
            element.sprite = skin.ElementIcon(Element.Wind);
        }
    }
}
