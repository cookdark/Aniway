using System.IO;
using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>HUD 그림 목록(HudSkin) 에셋을 불러오거나 처음 한 번 만들고, 빈 칸을 UI/Sprites/Game/Hud 폴더의 같은 이름 그림으로 채운다. 에디터 전용.
    /// Inspector에서 직접 넣은 그림은 그대로 둔다.</summary>
    static class HudSkinLoader
    {
        const string SkinPath = "Assets/_Aniway/ScriptableObjects/UI/HudSkin.asset";
        public const string Folder = StartArtImporter.GameFolder + "Hud/";

        public static HudSkin LoadOrCreate()
        {
            var skin = AssetDatabase.LoadAssetAtPath<HudSkin>(SkinPath);
            if (skin == null)
            {
                EnemyTestPrefabBuilder.EnsureFolder(Path.GetDirectoryName(SkinPath).Replace('\\', '/'));
                skin = ScriptableObject.CreateInstance<HudSkin>();
                AssetDatabase.CreateAsset(skin, SkinPath);
            }
            bool changed = FillTop(skin) | FillCenter(skin) | FillBottomLeft(skin) | FillBottomRight(skin);
            if (changed)
            {
                EditorUtility.SetDirty(skin);
                AssetDatabase.SaveAssetIfDirty(skin);
            }
            return skin;
        }

        static bool FillTop(HudSkin s)
        {
            bool c = Fill(ref s.JourneyPanel, "hud_journey_panel");
            c |= Fill(ref s.JourneyEmpty, "hud_journey_empty") | Fill(ref s.JourneyEmptyCurrent, "hud_journey_empty_current");
            c |= Fill(ref s.JourneySeed, "hud_journey_seed") | Fill(ref s.JourneySeedCurrent, "hud_journey_seed_current");
            c |= Fill(ref s.JourneyGem, "hud_journey_gem") | Fill(ref s.JourneyGemCurrent, "hud_journey_gem_current");
            c |= Fill(ref s.ProgressPlate, "hud_progress_plate") | Fill(ref s.ProgressBar, "hud_progress_bar");
            c |= Fill(ref s.RoomStart, "hud_progress_plate_start") | Fill(ref s.RoomStartCurrent, "hud_progress_plate_start_current");
            c |= Fill(ref s.RoomBattle, "hud_progress_plate_battle") | Fill(ref s.RoomBattleCurrent, "hud_progress_plate_battle_current");
            c |= Fill(ref s.RoomEvent, "hud_progress_plate_event") | Fill(ref s.RoomEventCurrent, "hud_progress_plate_event_current");
            c |= Fill(ref s.RoomBoss, "hud_progress_plate_boss") | Fill(ref s.RoomBossCurrent, "hud_progress_plate_boss_current");
            c |= Fill(ref s.TimePlate, "hud_time_plate");
            return c;
        }

        static bool FillCenter(HudSkin s)
        {
            bool c = Fill(ref s.WavePanel, "hud_wave_panel");
            c |= Fill(ref s.BossFrame, "hud_boss_bar_frame_nameplate") | Fill(ref s.BossFill, "hud_boss_bar_fill") | Fill(ref s.BossMarker, "hud_boss_bar_marker");
            c |= Fill(ref s.PillarPanel, "hud_pillar_panel") | Fill(ref s.PillarOff, "hud_pillar_panel_off");
            c |= Fill(ref s.Pillar25, "hud_pillar_panel_25") | Fill(ref s.Pillar50, "hud_pillar_panel_50") | Fill(ref s.Pillar75, "hud_pillar_panel_75");
            c |= Fill(ref s.PillarOn, "hud_pillar_on");
            c |= Fill(ref s.Banner, "hud_banner") | Fill(ref s.Arrow, "hud_arrow");
            return c;
        }

        static bool FillBottomLeft(HudSkin s)
        {
            bool c = Fill(ref s.SlotActive, "hud_slot_active") | Fill(ref s.SlotNormal, "hud_slot_normal") | Fill(ref s.SlotNumber, "hud_slot_number");
            c |= Fill(ref s.SlotHpBar, "hud_slot_hp_bar") | Fill(ref s.SlotHungerBar, "hud_slot_hungry_bar") | Fill(ref s.SlotType, "hud_slot_type");
            c |= Fill(ref s.ElementFire, "hud_element_fire") | Fill(ref s.ElementWater, "hud_element_water") | Fill(ref s.ElementEarth, "hud_element_earth");
            c |= Fill(ref s.ElementWind, "hud_element_wind") | Fill(ref s.ElementElectric, "hud_element_electric") | Fill(ref s.ElementPoison, "hud_element_poison");
            c |= Fill(ref s.FoodPlate, "hud_food_plate") | Fill(ref s.FoodIcon, "hud_food_icon") | Fill(ref s.FoodKey, "hud_food_key");
            c |= Fill(ref s.BlessingPlate, "hud_blessing_plate") | Fill(ref s.BlessingOn, "hud_blessing_on") | Fill(ref s.BlessingOff, "hud_blessing_off");
            c |= Fill(ref s.BuffFrame, "hud_buff_frame");
            return c;
        }

        static bool FillBottomRight(HudSkin s)
        {
            bool c = Fill(ref s.HabitSlot, "hud_habit_slot") | Fill(ref s.Dash, "hud_dash");
            c |= Fill(ref s.SkillRing, "hud_skill_ring") | Fill(ref s.SkillRingEmpty, "hud_skill_ring_empty") | Fill(ref s.RingSmall, "hud_ring_small");
            c |= Fill(ref s.SkillLock, "hud_skill_lock") | Fill(ref s.SkillNamePlate, "hud_skill_name-plate1") | Fill(ref s.DashNamePlate, "hud_skill_name-plate2");
            c |= Fill(ref s.KeyBadgeWide, "hud_key_badge1") | Fill(ref s.KeyBadgeSmall, "hud_key_badge2") | Fill(ref s.KeyMouse, "hud_key_badge_mouse");
            return c;
        }

        /// <summary>동물 카드 데이터의 빈 '둥근 스킬 그림' 칸을 Hud/Skills/skill_round_동물.png로 채운다. 채운 칸 수를 돌려준다.</summary>
        public static int FillSkillRounds(AnimalCardData[] cards)
        {
            int filled = 0;
            foreach (AnimalCardData card in cards)
            {
                if (card == null || card.Animal == null || card.SkillRound != null) continue;
                card.SkillRound = AssetDatabase.LoadAssetAtPath<Sprite>($"{Folder}Skills/skill_round_{card.Animal.AnimalId.ToLowerInvariant()}.png");
                if (card.SkillRound == null) continue;
                EditorUtility.SetDirty(card);
                filled++;
            }
            return filled;
        }

        // 빈 칸이면 Hud 폴더의 file.png를 넣는다. 넣었으면 true
        static bool Fill(ref Sprite slot, string file)
        {
            if (slot != null) return false;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder + file + ".png");
            if (sprite == null) return false;
            slot = sprite;
            return true;
        }
    }
}
