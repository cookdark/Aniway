using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace AniWay
{
    internal sealed partial class FieldGuideWindow
    {
        private const float RunPortraitCenter = 119.5f;
        private const float RunPortraitFloor = 220f;
        private const float RunPortraitScale = 3.5f;

        private void DrawRun()
        {
            bool hasRun = _player != null;
            PlayerPartyController party = hasRun ? _player.GetComponent<PlayerPartyController>() : null;
            var stage = hasRun ? FindFirstObjectByType<StageLabFlow>() : null;
            var waves = stage != null ? stage.StageWaves : hasRun ? FindFirstObjectByType<RoomWaves>() : null;

            Panel(new Rect(147, 249, 800, 458));
            Panel(new Rect(969, 249, 804, 458));
            Label(_body, "내 파티", new Rect(179, 269, 668, 62), 43, Cream);
            Label(_body, "이번 판의 적", new Rect(1001, 269, 668, 62), 43, Cream);
            Rule(_body, 179, 333, 728);
            Rule(_body, 1001, 333, 728);

            for (int i = 0; i < RunSetup.PartySize; i++)
            {
                PlayerAnimalState state = party != null ? party.GetState(i) : null;
                AnimalCardData member = state != null ? _art.Card(state.Data.AnimalId) : null;
                RunCard(180 + 244 * i, state?.Data.DisplayName, member, state?.Status);

                EnemyData configured = waves != null && i < waves.Foes.Count && waves.Foes[i] != null ? waves.Foes[i].Data : null;
                PlayerAnimalData chosen = hasRun && i < RunSetup.Foes.Count ? RunSetup.Foes[i] : null;
                AnimalCardData foe = configured != null ? _art.Card(configured) : chosen != null ? _art.Card(chosen.AnimalId) : null;
                RunCard(1002 + 244 * i, foe?.Animal.DisplayName ?? configured?.DisplayName ?? chosen?.DisplayName,
                    foe, null, corrupted: true);
            }

            Panel(new Rect(147, 723, 1626, 91));
            RunStat(178, 776, "현재 위치", stage != null ? StageHudProgress.DescribeLocation(stage).Replace("·", " · ") : "?", Mint);
            RunStat(976, 359, "처치", stage?.Result != null ? $"{stage.Result.Killed}마리" : "?", Gold);
            RunStat(1367, 362, "정화", stage?.Result != null ? $"{stage.Result.Purified}마리" : "?", Mint);

            DrawRunRewards(hasRun);
        }

        private void RunCard(float x, string name, AnimalCardData animal, PlayerAnimalStatus? status, bool corrupted = false)
        {
            Transform card = Art(_body, "Run Card", new Rect(x, 351, 239, 327), _art.Menu.CardNormal, sliced: true).transform;
            Art(card, "Backplate", new Rect(15, 16, 209, 225), _art.Image("PartyBackdrop"),
                tint: corrupted ? new Color32(187, 163, 191, 255) : Color.white);
            Sprite portrait = corrupted ? Portrait(animal, true) : _art.RunPortrait(animal);
            if (portrait != null)
                Art(card, "Portrait", RunPortraitBounds(portrait, animal.Animal.AnimalId, corrupted), portrait,
                    tint: status == PlayerAnimalStatus.Defeated ? new Color32(154, 138, 135, 255) : Color.white);
            else Label(card, "?", new Rect(11, 11, 217, 230), 102, Soft, TextAlignmentOptions.Center);
            if (status == PlayerAnimalStatus.Defeated)
            {
                Label(card, name ?? "?", new Rect(5, 242, 229, 49), 31, Cream, TextAlignmentOptions.Center);
                Label(card, "전투 불능", new Rect(5, 287, 229, 30), 23, Gold, TextAlignmentOptions.Center, false);
                return;
            }

            bool departed = status is PlayerAnimalStatus.Returned or PlayerAnimalStatus.Consumed;
            if (departed)
                Art(card, "Departed", new Rect(6, 6, 227, 315), _art.Image("Plate"),
                    sliced: true, tint: new Color32(12, 10, 15, 165));
            Label(card, name ?? "?", new Rect(5, 248, 229, 68), 31, departed ? Soft : Cream, TextAlignmentOptions.Center);
            if (!departed) return;
            bool returned = status == PlayerAnimalStatus.Returned;
            var color = returned ? new Color32(136, 213, 255, 255) : new Color32(255, 124, 121, 255);
            var badge = Plate(card, "Departure badge", new Rect(42, 135, 155, 57));
            Label(badge.transform, returned ? "귀향" : "포식", new Rect(0, 0, 155, 57),
                36, color, TextAlignmentOptions.Center);
        }

        private static Rect RunPortraitBounds(Sprite portrait, string animalId, bool corrupted)
        {
            Vector2 size = portrait.rect.size;
            float floor = RunPortraitFloor;
            if (corrupted)
            {
                // Fit the tight guide portraits inside the dimensions of the original idle art.
                Vector2 idleSize = animalId switch
                {
                    "Fox" => new(45, 47),
                    "Roadrunner" => new(43, 47),
                    "Cobra" => new(38, 48),
                    "Turtle" => new(47, 36),
                    "Rhino" => new(48, 40),
                    "Platypus" => new(48, 26),
                    _ => new(48, 48)
                };
                size *= Mathf.Min(idleSize.x / size.x, idleSize.y / size.y);
            }
            else floor += 2f * RunPortraitScale; // The party frames have two transparent pixels under their feet.

            size *= RunPortraitScale;
            return new Rect(RunPortraitCenter - size.x * .5f, floor - size.y, size.x, size.y);
        }

        private void RunStat(float x, float width, string caption, string value, Color color)
        {
            Transform stat = Plate(_body, caption, new Rect(x, 739, width, 59)).transform;
            Label(stat, caption, new Rect(19, 0, 170, 59), 29, Cream);
            Label(stat, value, new Rect(184, 0, width - 204, 59), 31, color);
        }

        private void DrawRunRewards(bool hasRun)
        {
            var traits = new List<(Sprite icon, string name, string description)>();
            var skills = new List<(Sprite icon, string name, string description)>();
            var buffs = new List<(Sprite icon, string name, string description)>();
            int acquiredBlessings = 0, heldBlessings = 0;

            if (hasRun && _player.TryGetComponent(out PlayerFarewellController farewell))
            {
                foreach (PlayerFarewellRecord entry in farewell.History)
                {
                    AnimalCardData card = _art.Card(entry.AnimalId);
                    if (entry.Method == PlayerAnimalStatus.Returned)
                    {
                        acquiredBlessings++;
                        if (card != null) traits.Add((card.TraitIcon, card.TraitName, card.TraitLine));
                    }
                    else if (entry.Method == PlayerAnimalStatus.Consumed && card != null)
                        skills.Add((card.SkillIcon, card.SkillName, card.SkillLine));
                }
            }
            if (hasRun && _player.TryGetComponent(out PlayerBlessings blessings)) heldBlessings = blessings.Count;
            if (hasRun && _player.TryGetComponent(out PlayerBuffs playerBuffs))
            {
                foreach (BuffData buff in playerBuffs.Owned)
                    buffs.Add((buff.Icon, buff.DisplayName, buff.Description));
            }

            Panel(new Rect(147, 829, 1626, 138));
            Label(_body, "획득 보상", new Rect(175, 847, 200, 94), 35, Gold);
            RewardGroup(376, "습성", hasRun, traits, unframed: true);
            RewardGroup(717, "스킬", hasRun, skills, unframed: true);
            RewardGroup(1058, "축복", hasRun, null, acquiredBlessings, heldBlessings);
            RewardGroup(1399, "버프", hasRun, buffs);
        }

        private void RewardGroup(float x, string title, bool hasRun, List<(Sprite icon, string name, string description)> rewards,
            int acquired = 0, int held = 0, bool unframed = false)
        {
            Art(_body, "Divider", new Rect(x, 851, 1, 93), null, tint: Bronze);
            Label(_body, title, new Rect(x + 8, 842, 324, 43), 27, Cream, TextAlignmentOptions.Center);
            if (!hasRun || (rewards == null ? acquired == 0 : rewards.Count == 0))
            {
                Label(_body, hasRun ? "없음" : "?", new Rect(x + 8, 882, 324, 59),
                    hasRun ? 23 : 33, Soft, TextAlignmentOptions.Center, false);
                return;
            }
            if (rewards == null)
            {
                RewardIcon(x + 76, 883, 47, _art.Menu.FarewellBlessing, "축복");
                Label(_body, $"보유 {held} · 획득 {acquired}", new Rect(x + 133, 883, 198, 47), 24, Mint, bold: false);
                return;
            }

            float size = Mathf.Min(47, 292f / rewards.Count - 6f);
            float left = x + 169 - ((size + 6) * rewards.Count - 6) * .5f;
            for (int i = 0; i < rewards.Count; i++)
                RewardIcon(left + i * (size + 6), 885, size, rewards[i].icon, rewards[i].name, rewards[i].description, unframed);
        }

        private void RewardIcon(float x, float y, float size, Sprite icon, string text, string description = null, bool unframed = false)
        {
            var area = new Rect(x, y, size, size);
            var tile = unframed ? Art(_body, text, area, null, tint: Color.clear) : Plate(_body, text, area);
            tile.raycastTarget = true;
            var iconBounds = new Rect(3, 3, size - 6, size - 6);
            if (icon != null)
            {
                if (unframed) UnframedIcon(tile.transform, iconBounds, icon);
                else Art(tile.transform, "Icon", iconBounds, icon, true);
            }
            else Label(tile.transform, "?", new Rect(0, 0, size, size), 24, Soft, TextAlignmentOptions.Center);
            if (string.IsNullOrWhiteSpace(description))
                Tooltip(tile.rectTransform, _body, text, 180, 42, true);
            else EffectTooltip.Bind(tile, _art.Font, () => (text, description));
        }
    }
}
