using UnityEngine;

namespace AniWay
{
    /// <summary>전투 HUD 그림 목록(에셋 하나). 디자인 담당이 그림을 바꿀 때 여기 칸만 바꾸면 된다.
    /// 메뉴 'HUD 디자인 입히기'가 UI/Sprites/Game/Hud 폴더의 같은 이름 그림으로 빈 칸을 채운다(Inspector에서 넣은 그림은 그대로).
    /// HUD 부품은 상태에 따라 그림을 바꿀 때(지금 스테이지·지금 방·기둥 진행) 이 목록에서 고른다.</summary>
    [CreateAssetMenu(menuName = "AniWay/UI/HUD Skin", fileName = "HudSkin")]
    public sealed class HudSkin : ScriptableObject
    {
        public enum JourneyMark { Empty, Seed, Gem }       // 스테이지 결과: 아직 · 정화(씨앗) · 처치(보석)
        public enum RoomKind { Start, Battle, Event, Boss }

        [Header("위 왼쪽 — 여정")]
        public Sprite JourneyPanel;
        public Sprite JourneyEmpty, JourneyEmptyCurrent, JourneySeed, JourneySeedCurrent, JourneyGem, JourneyGemCurrent;

        [Header("위 오른쪽 — 방 진행·시간")]
        public Sprite ProgressPlate;
        public Sprite ProgressBar;
        public Sprite RoomStart, RoomStartCurrent, RoomBattle, RoomBattleCurrent, RoomEvent, RoomEventCurrent, RoomBoss, RoomBossCurrent;
        public Sprite TimePlate;

        [Header("가운데 위 — 웨이브·보스·기둥")]
        public Sprite WavePanel;
        public Sprite BossFrame, BossFill, BossMarker;
        public Sprite PillarPanel;
        public Sprite PillarOff, Pillar25, Pillar50, Pillar75, PillarOn;

        [Header("가운데 — 방 이름 띠·화면 밖 적")]
        public Sprite Banner;
        public Sprite Arrow;

        [Header("아래 왼쪽 — 파티 칸")]
        public Sprite SlotActive, SlotNormal;
        public Sprite SlotNumber;
        public Sprite SlotHpBar, SlotHungerBar;
        [Tooltip("칸 오른쪽 위의 빈 원(안에 속성 아이콘)")]
        public Sprite SlotType;
        public Sprite ElementFire, ElementWater, ElementEarth, ElementWind, ElementElectric, ElementPoison;

        [Header("아래 왼쪽 — 음식·축복·버프")]
        public Sprite FoodPlate, FoodIcon, FoodKey;
        public Sprite BlessingPlate, BlessingOn, BlessingOff;
        public Sprite BuffFrame;

        [Header("오른쪽 아래 — 습성 칸·대시·스킬")]
        [Tooltip("귀향으로 얻은 습성 칸(빈 칸 그림)")]
        public Sprite HabitSlot;
        public Sprite Dash;
        [Tooltip("큰 스킬 원 테두리(가운데가 뚫려 있다)와 스킬이 없을 때의 빈 원")]
        public Sprite SkillRing, SkillRingEmpty;
        public Sprite SkillRingFire, SkillRingWater, SkillRingWind, SkillRingEarth, SkillRingPoison, SkillRingElectric;

        public Sprite SkillElementRing(Element element) => element switch
        {
            Element.Fire => SkillRingFire,
            Element.Water => SkillRingWater,
            Element.Wind => SkillRingWind,
            Element.Earth => SkillRingEarth,
            Element.Poison => SkillRingPoison,
            Element.Electric => SkillRingElectric,
            _ => null,
        };
        [Tooltip("보조 스킬 원 테두리(가운데가 뚫려 있다)")]
        public Sprite RingSmall;
        public Sprite SkillLock;
        [Tooltip("이름판: 스킬(큰 판)·대시(작은 판)")]
        public Sprite SkillNamePlate, DashNamePlate;
        [Tooltip("키 배지: 넓은 것(대시 키)·작은 것(Q·마우스), 마우스 그림")]
        public Sprite KeyBadgeWide, KeyBadgeSmall, KeyMouse;

        /// <summary>여정 원 하나. current: 지금 있는 스테이지(노란 테 그림).</summary>
        public Sprite Journey(JourneyMark mark, bool current) => mark switch
        {
            JourneyMark.Seed => current ? JourneySeedCurrent : JourneySeed,
            JourneyMark.Gem => current ? JourneyGemCurrent : JourneyGem,
            _ => current ? JourneyEmptyCurrent : JourneyEmpty,
        };

        /// <summary>방 진행 아이콘 하나. current: 지금 있는 방(노란 테 그림).</summary>
        public Sprite Room(RoomKind kind, bool current) => kind switch
        {
            RoomKind.Start => current ? RoomStartCurrent : RoomStart,
            RoomKind.Battle => current ? RoomBattleCurrent : RoomBattle,
            RoomKind.Event => current ? RoomEventCurrent : RoomEvent,
            _ => current ? RoomBossCurrent : RoomBoss,
        };

        /// <summary>속성 아이콘(파티 칸의 빈 원 안). 무속성이면 없음.</summary>
        public Sprite ElementIcon(Element element) => element switch
        {
            Element.Fire => ElementFire,
            Element.Water => ElementWater,
            Element.Earth => ElementEarth,
            Element.Wind => ElementWind,
            Element.Electric => ElementElectric,
            Element.Poison => ElementPoison,
            _ => null,
        };

        /// <summary>오염 기둥 하나의 정화 진행도(0~1)에 맞는 그림. 그림이 다섯 단계라 가장 가까운 단계를 고른다(0이면 빈 기둥, 1이면 다 찬 기둥).</summary>
        public Sprite Pillar(float progress)
        {
            if (progress <= 0f) return PillarOff;
            if (progress >= 1f) return PillarOn;
            return progress < 0.375f ? Pillar25 : progress < 0.625f ? Pillar50 : Pillar75;
        }
    }
}
