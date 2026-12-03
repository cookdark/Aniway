using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    internal sealed partial class FieldGuideWindow
    {
        private Material _enemyPreviewMaterial;

        // Top offset and height in each source strip, in catalog order.
        private static readonly Vector2[] AnimalPortraitCrops =
        {
            new(7, 181), new(8, 181), new(51, 127), new(5, 181), new(29, 154), new(20, 165)
        };
        private static readonly Vector2[] EnemyPortraitCrops =
        {
            new(65, 121), new(58, 127), new(57, 128), new(24, 162), new(87, 99), new(60, 124)
        };
        private static readonly Vector2[] ElitePortraitCrops =
        {
            new(65, 127), new(54, 138), new(52, 140), new(20, 172), new(8, 186), new(56, 136)
        };
        private static readonly Vector2[] BossPortraitCrops = { new(32, 112), new(4, 143), new(31, 113) };

        private void OnDestroy()
        {
            if (_enemyPreviewMaterial != null) Destroy(_enemyPreviewMaterial);
        }

        private void DrawAnimals()
        {
            Split();
            DrawRoster(enemies: false);

            int index = CatalogIndex(_animal);
            AnimalCardData card = _art.Animals[index];
            var element = _art.Palette.Find(card.Animal.Element);
            Color color = element?.Color ?? Gold;
            string elementName = element?.DisplayName ?? StageHudParty.ElementName(card.Animal.Element);
            Heading(card.Animal.DisplayName, elementName, color, 110, element?.Icon);
            Transform banner = Plate(_body, "Illustration Border", new Rect(608, 350, 1125, 211)).transform;
            FramedPortrait(banner, new Rect(2, 2, 1121, 207), _art.Illustration("Animals", index, _art.Animals.Length),
                AnimalPortraitCrops[index]);
            Detail(578, "속성", elementName, FieldGuideEntries.ElementDescription(card.Animal.Element), element?.Icon, color);
            Detail(697, "스킬", card.SkillName, card.SkillLine, card.SkillIcon, color, unframed: true);
            Detail(816, "습성", card.TraitName, card.TraitLine, card.TraitIcon, color, unframed: true);
        }

        private static int CatalogIndex(int row) => row < 2 ? 1 - row : row;

        private void DrawRoster(bool enemies)
        {
            int selected = enemies ? _enemy : _animal;
            float top = enemies ? 347 : 289;
            float step = enemies ? 96 : 106;
            for (int i = 0; i < _art.Animals.Length; i++)
            {
                int row = i;
                AnimalCardData card = _art.Animals[CatalogIndex(row)];
                ChooseRow(card.Animal.DisplayName, null, Portrait(card, enemies),
                    new Rect(171, top + step * row, 351, 84), selected == row, () =>
                    {
                        if (enemies) _enemy = row;
                        else _animal = row;
                        DrawPage();
                    });
            }
        }

        private static void FramedPortrait(Transform parent, Rect area, Sprite sprite, Vector2 verticalCrop, float? centerX = null)
        {
            Rect source = sprite.rect;
            float height = verticalCrop.y;
            float width = height * area.width / area.height;
            float x = Mathf.Clamp((centerX ?? source.width * .5f) - width * .5f, 0, source.width - width);
            CroppedArt(parent, "Illustration", area, sprite, new Rect(x / source.width,
                1f - (verticalCrop.x + height) / source.height, width / source.width, height / source.height));
        }

        private static void UnframedIcon(Transform parent, Rect bounds, Sprite icon)
        {
            // The border is baked into the original farewell artwork.
            if (icon != null) CroppedArt(parent, "Icon", bounds, icon, new Rect(.15f, .15f, .7f, .7f));
        }

        private void Detail(float y, string label, string title, string description, Sprite icon, Color color, bool unframed = false)
        {
            Transform row = Plate(_body, label, new Rect(608, y, 1125, 108)).transform;
            var iconBounds = new Rect(19, 26, 56, 56);
            if (unframed) UnframedIcon(row, iconBounds, icon);
            else Art(row, "Icon", iconBounds, icon, true);
            Label(row, label, new Rect(90, 0, 170, 108), 31, Cream);
            Art(row, "Divider", new Rect(282, 16, 1, 76), null, tint: Bronze);
            Label(row, title, new Rect(310, 10, 774, 39), 31, color);
            Label(row, description, new Rect(311, 47, 782, 55), 27, Soft, bold: false)
                .textWrappingMode = TextWrappingModes.Normal;
        }

        private void DrawEnemies()
        {
            Split();
            EnemyFilter(false, 171);
            EnemyFilter(true, 350);
            DrawRoster(enemies: true);

            int index = CatalogIndex(_enemy);
            Heading(_art.Animals[index].Animal.DisplayName, _elite ? "엘리트" : "일반", _elite ? Purple : Gold, _elite ? 114 : 94);
            EnemyData enemy = _art.Enemies[index];
            FieldGuideEntries.Foe entry = FieldGuideEntries.Foes[index];
            EnemyAttackData basic = Array.Find(enemy.Attacks, attack => attack != null && attack.AttackName == entry.Basic.Name);
            EnemyAttackData skill = Array.Find(enemy.Attacks, attack => attack != null && attack.AttackName == entry.Skill.Name);
            Sprite basicFx = AttackFrame(EnemyAttackFx.PreviewSlot(enemy, basic));
            Sprite skillFx = AttackFrame(EnemyAttackFx.PreviewSlot(enemy, skill));
            bool eliteBasic = _elite && entry.EliteUpgradesBasic;
            bool eliteSkill = _elite && !entry.EliteUpgradesBasic;
            Transform panel = Plate(_body, "Enemy effects", new Rect(608, 350, 1125, 211)).transform;
            EnemyPortrait(panel, new Rect(2, 2, 433, 207), index, _elite);
            Art(panel, "Preview divider", new Rect(435, 20, 1, 171), null, tint: Bronze);
            AttackPreview(panel, new Rect(445, 20, 326, 171), basicFx, basic, eliteBasic);
            Art(panel, "Attack divider", new Rect(780, 20, 1, 171), null, tint: Bronze);
            AttackPreview(panel, new Rect(790, 20, 326, 171), skillFx, skill, eliteSkill);
            Label(_body, "공격 패턴", new Rect(612, 568, 700, 47), 33, Gold);
            Rule(_body, 612, 617, 1118);
            Attack(632, eliteBasic ? entry.Elite : entry.Basic, basicFx, eliteBasic ? Purple : Cream);
            Attack(732, eliteSkill ? entry.Elite : entry.Skill, skillFx, eliteSkill ? Purple : Cream);
            LineItem(new Rect(608, 832, 1125, 99), "대응 팁", entry.Tip, Gold);
        }

        private static Sprite AttackFrame(FxSlot slot)
        {
            FrameFx prefab = slot?.Prefab;
            return prefab != null ? prefab.FrameAt(prefab.Duration * .5f) : null;
        }

        private void EnemyPortrait(Transform parent, Rect bounds, int index, bool elite)
        {
            Sprite portrait = _art.Illustration(elite ? "Elites" : "Enemies", index, _art.Animals.Length);
            FramedPortrait(parent, bounds, portrait, (elite ? ElitePortraitCrops : EnemyPortraitCrops)[index], 232);
        }

        private void AttackPreview(Transform panel, Rect area, Sprite frame, EnemyAttackData attack, bool enhanced)
        {
            if (attack is ProjectileAttackData projectile && projectile.Count > 1)
            {
                EliteRules rules = enhanced ? EliteRules.Load() : null;
                int shots = rules != null ? rules.SpreadCount : projectile.Count;
                float spread = rules != null ? rules.SpreadDegrees : projectile.SpreadDegrees;
                for (int i = 0; i < shots; i++)
                {
                    float offset = shots > 1 ? i / (shots - 1f) * 2f - 1f : 0f;
                    var shot = AttackArt(panel, new Rect(area.center.x - 45.5f - 40 * Mathf.Abs(offset),
                        area.center.y - 27.5f + 53 * offset, 91, 55), frame);
                    shot.rectTransform.pivot = new Vector2(.5f, .5f);
                    shot.rectTransform.anchoredPosition += new Vector2(45.5f, -27.5f);
                    shot.rectTransform.localRotation = Quaternion.Euler(0, 0, -offset * spread * .5f);
                }
            }
            else if (enhanced && attack is ChargeAttackData)
            {
                float half = area.width * .5f;
                AttackArt(panel, new Rect(area.x, area.y + 12, half, area.height - 24), frame);
                AttackArt(panel, new Rect(area.x + half, area.y + 12, half, area.height - 24), frame);
            }
            else if (enhanced && attack is LineAttackData)
            {
                EliteRules rules = EliteRules.Load();
                FxSlot ground = rules.CobraPoisonGround?.Prefab != null ? rules.CobraPoisonGround : rules.PoisonPuddle;
                AttackArt(panel, new Rect(area.x, area.y + 4, area.width, 102), frame);
                AttackArt(panel, new Rect(area.x, area.y + 90, area.width, 72), AttackFrame(ground));
            }
            else AttackArt(panel, area, frame);
        }

        private Image AttackArt(Transform parent, Rect bounds, Sprite frame)
        {
            var image = Art(parent, "Attack effect", bounds, frame, true);
            if (frame == null) return image;
            if (_enemyPreviewMaterial == null && EnemyAttackFx.CorruptionMaterial != null)
            {
                _enemyPreviewMaterial = new Material(EnemyAttackFx.CorruptionMaterial) { name = "Enemy Attack Fx (Field Guide)" };
                _enemyPreviewMaterial.EnableKeyword("ANIWAY_UI");
            }
            image.material = _enemyPreviewMaterial;
            return image;
        }

        private void EnemyFilter(bool elite, float x)
        {
            string text = elite ? "엘리트" : "일반";
            string face = _elite == elite ? (elite ? "EliteSelected" : "RowSelected") : "Row";
            var button = Press(_body, text, new Rect(x, 278, 172, 52), _art.Image(face), _art.Image("RowHover"),
                () => { _elite = elite; DrawPage(); }, sliced: true);
            Label(button.transform, text, new Rect(0, 0, 172, 52), 29, _elite == elite ? (elite ? Purple : Gold) : Soft, TextAlignmentOptions.Center);
        }

        private void Attack(float y, FieldGuideEntries.Pattern entry, Sprite effect, Color color)
        {
            Transform row = Plate(_body, entry.Name, new Rect(608, y, 1125, 88)).transform;
            AttackArt(row, new Rect(9, 4, 86, 80), effect);
            Label(row, entry.Name, new Rect(99, 7, 970, 38), 31, color);
            Label(row, entry.Description, new Rect(100, 43, 994, 38), 26, Soft, bold: false);
        }

        private void DrawTerrain()
        {
            Split();
            FieldGuideEntries.Terrain[] entries = FieldGuideEntries.Terrains;
            // The first two strips are contamination views. Elite mobs use the enemy illustrations.
            const int illustrationCount = 5;
            bool eliteEntry = _terrain == FieldGuideEntries.EliteMob;
            bool contamination = _terrain == FieldGuideEntries.Contamination;
            Sprite swampPool = _art.Image("SwampPool");
            for (int i = 0; i < entries.Length; i++)
            {
                int row = i;
                Sprite thumbnail = i switch
                {
                    FieldGuideEntries.EliteMob => Portrait(_art.Card("Roadrunner"), true),
                    FieldGuideEntries.SwampPool => swampPool,
                    _ => _art.Illustration("TerrainThumbs", i, illustrationCount)
                };
                ChooseRow(entries[i].Name, entries[i].Region, thumbnail,
                    new Rect(171, 281 + i * 132, 351, 113), _terrain == i, () => { _terrain = row; DrawPage(); });
            }

            FieldGuideEntries.Terrain entry = entries[_terrain];
            Color color = contamination || eliteEntry ? Purple : _terrain == FieldGuideEntries.SwampPool ? Mint : Gold;
            Heading(entry.Name, entry.Region, color, contamination || eliteEntry ? 177 : 240);
            if (contamination)
            {
                ContaminationView(608, 0, "2스테이지 · 늪지대", Mint, .24f, illustrationCount);
                ContaminationView(1178, 1, "3스테이지 · 사막", Gold, .15f, illustrationCount);
            }
            else if (eliteEntry)
            {
                EliteMobView(608, "Roadrunner");
                EliteMobView(1178, "Cobra");
            }
            else if (_terrain == FieldGuideEntries.SwampPool)
            {
                Plate(_body, "Illustration Border", new Rect(608, 350, 1125, 311));
                CroppedArt(_body, "Swamp pool", new Rect(832, 352, 677, 307), swampPool, new Rect(0, .10f, 1, .64f));
            }
            else Banner(new Rect(608, 350, 1125, 311), _art.Illustration("Terrain", _terrain, illustrationCount));
            LineItem(new Rect(608, 676, 1125, 58), eliteEntry ? "등장 지역" : "등장 지형", entry.Location, color);
            LineItem(new Rect(608, 740, 1125, 58), eliteEntry ? "등장 조건" : "발생 조건", entry.Condition, Gold);
            LineItem(new Rect(608, 804, 1125, 58), eliteEntry ? "특징" : "효과", entry.Effect, Gold);
            LineItem(new Rect(608, 868, 1125, 58), "대응 팁", entry.Tip, Gold);
        }

        private void EliteMobView(float x, string animalId)
        {
            int index = Array.IndexOf(_art.Animals, _art.Card(animalId));
            if (index < 0) return;
            string name = _art.Animals[index].Animal.DisplayName;
            Transform card = Plate(_body, name, new Rect(x, 350, 555, 311)).transform;
            EnemyPortrait(card, new Rect(3, 3, 549, 256), index, true);
            Label(card, name, new Rect(0, 263, 555, 45), 27, Purple, TextAlignmentOptions.Center);
        }

        private void ContaminationView(float x, int index, string name, Color color, float cropX, int count)
        {
            Transform card = Plate(_body, name, new Rect(x, 350, 555, 311)).transform;
            CroppedArt(card, "Contaminated terrain", new Rect(3, 3, 549, 256), _art.Illustration("Terrain", index, count),
                new Rect(cropX, 0, .62f, 1));
            Label(card, name, new Rect(0, 263, 555, 45), 27, color, TextAlignmentOptions.Center);
        }

        private void LineItem(Rect area, string title, string value, Color color)
        {
            Transform row = Plate(_body, title, area).transform;
            Label(row, title, new Rect(32, 0, 210, area.height), 29, color);
            Art(row, "Divider", new Rect(254, 12, 1, area.height - 24), null, tint: Bronze);
            Label(row, value, new Rect(278, 0, area.width - 305, area.height), 26, Soft, bold: false);
        }

        private void DrawBosses()
        {
            Panel(new Rect(147, 249, 1626, 718));
            string[] names = FieldGuideEntries.BossNames;
            for (int i = 0; i < names.Length; i++)
            {
                float x = 176 + i * 530;
                Plate(_body, names[i], new Rect(x, 277, 508, 285));
                Transform banner = Plate(_body, "Illustration Border", new Rect(x + 12, 289, 484, 163)).transform;
                FramedPortrait(banner, new Rect(2, 2, 480, 159), _art.Illustration("Bosses", i, names.Length),
                    BossPortraitCrops[i]);
                Label(_body, names[i], new Rect(x, 458, 508, 56), 41, Cream, TextAlignmentOptions.Center);
                Pill(FieldGuideEntries.BossRegions[i], x + 134, 511, 240, i == 0 ? new Color32(185, 220, 233, 255) : i == 1 ? Mint : Gold);
            }

            Plate(_body, "공통 기믹", new Rect(176, 580, 1568, 356));
            Label(_body, "공통 기믹", new Rect(204, 589, 500, 53), 37, Gold);
            Rule(_body, 201, 644, 1518);
            Mechanic(659, "오염 기둥과 정화", "보스가 약해져 격앙에 들어가면 오염 기둥 3개가 나타납니다.\n기둥을 모두 정화하면 보스가 기절하고, 본체를 정화할 수 있습니다.",
                _art.Pillar, Purple);
            Mechanic(747, "격앙과 피해 감소", "격앙 상태에서는 보스가 받는 피해가 감소합니다.", _art.Defense, Gold);
            Mechanic(835, "경직 게이지", "속박·마비·넉백 등으로 경직 게이지를 깎을 수 있습니다.\n게이지가 모두 닳으면 보스가 잠시 경직됩니다.", null, Gold);
        }

        private void Mechanic(float y, string title, string text, Sprite icon, Color color)
        {
            Transform row = Plate(_body, title, new Rect(198, y, 1524, 78)).transform;
            if (icon != null) Art(row, "Icon", new Rect(25, 11, 56, 56), icon, true);
            else
            {
                Plate(row, "Empty gauge", new Rect(26, 35, 53, 14));
                Art(row, "Empty gauge track", new Rect(30, 40, 45, 4), null, tint: Bronze);
            }
            Label(row, title, new Rect(99, 0, 315, 78), 31, color);
            Art(row, "Divider", new Rect(436, 15, 1, 48), null, tint: Bronze);
            Label(row, text, new Rect(466, 3, 1032, 72), 27, Soft, bold: false);
        }

        private void DrawCombat()
        {
            Panel(new Rect(147, 249, 784, 718));
            Panel(new Rect(953, 249, 820, 718));
            IllustrationCard(new Rect(177, 408, 276, 348), "전투", "Fight", "공격 예고", Gold);
            IllustrationCard(new Rect(536, 296, 362, 247), "처치", "Defeat", null, Gold);
            DrawPurificationCard();
            Rule(_body, 453, 583, 35);
            Art(_body, "Branch", new Rect(487, 419, 2, 321), null, tint: Gold);
            Rule(_body, 488, 420, 40);
            Rule(_body, 488, 738, 40);
            Label(_body, "›", new Rect(515, 397, 24, 47), 38, Gold, TextAlignmentOptions.Center);
            Label(_body, "›", new Rect(515, 715, 24, 47), 38, Gold, TextAlignmentOptions.Center);

            Label(_body, "보상", new Rect(979, 272, 767, 71), 46, Cream, TextAlignmentOptions.Center);
            Rule(_body, 979, 349, 767);
            RewardHeader("처치", new Rect(1118, 370, 304, 65), Gold);
            RewardHeader("정화", new Rect(1434, 370, 304, 65), Mint);
            RewardHeader("잡몹", new Rect(979, 450, 133, 208), Cream);
            RewardHeader("보스", new Rect(979, 673, 133, 208), Cream);
            RewardCell(new Rect(1118, 450, 304, 208), "음식 획득", null, _art.Food, Gold);
            RewardCell(new Rect(1434, 450, 304, 208), "HP 회복 및 음식", null, _art.Healing, Mint, _art.Food);
            RewardCell(new Rect(1118, 673, 304, 208), $"오염 효과 −{StageContamination.PenaltyRemovedPerKill}%p",
                $"최저 {StageContamination.MinimumPenaltyPercent}%", _art.Defense, Gold);
            DrawContaminationReward();
        }

        private void DrawPurificationCard()
        {
            const float shownHealth = .35f;
            Transform card = Plate(_body, "정화", new Rect(536, 601, 362, 272)).transform;
            Label(card, "정화", new Rect(0, 6, 362, 52), 33, Mint, TextAlignmentOptions.Center);
            Transform scene = Plate(card, "Purification illustration", new Rect(14, 63, 334, 167)).transform;
            CroppedArt(scene, "Weak enemy", new Rect(3, 3, 328, 139), _art.Image("Purify"), new Rect(0, .175f, 1, .825f));
            Art(scene, "HP frame", new Rect(14, 135, 306, 25), null, tint: Soft);
            Art(scene, "HP track", new Rect(16, 137, 302, 21), null, tint: Shade);
            var fill = Art(scene, "HP fill", new Rect(16, 137, 302, 21), _art.Hud.SlotHpBar, tint: Mint);
            fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            fill.fillAmount = shownHealth;
            Label(scene, "HP 35%", new Rect(16, 136, 302, 23), 17, Cream, TextAlignmentOptions.Center);
            Label(card, "약해진 적", new Rect(0, 232, 362, 38), 26, Soft, TextAlignmentOptions.Center);
        }

        private void DrawContaminationReward()
        {
            const int removed = StageContamination.ZonesRemovedPerPurification;
            string title = $"오염 구역 −{removed}칸";
            Transform cell = Plate(_body, title, new Rect(1434, 673, 304, 208)).transform;
            Sprite tile = Resources.Load<Sprite>("ContaminationSwamp");
            const float size = 45;
            const float gap = 8;
            float start = (304 - (removed * (size + gap) - gap)) * .5f;
            for (int i = 0; i < removed; i++)
            {
                float x = start + i * (size + gap);
                Art(cell, "Tile border", new Rect(x, 48, size, size), null, tint: Purple);
                Art(cell, "Contamination tile", new Rect(x + 2, 50, size - 4, size - 4), tile);
            }
            Label(cell, title, new Rect(9, 106, 286, 54), 31, Mint, TextAlignmentOptions.Center);
        }

        private void IllustrationCard(Rect area, string title, string art, string caption, Color color)
        {
            Plate(_body, title, area);
            Label(_body, title, new Rect(area.x, area.y + 6, area.width, 52), 33, color, TextAlignmentOptions.Center);
            Banner(new Rect(area.x + 14, area.y + 63, area.width - 28, area.height - (caption == null ? 76 : 105)), _art.Image(art));
            if (caption != null)
                Label(_body, caption, new Rect(area.x, area.yMax - 40, area.width, 38), 26, Soft, TextAlignmentOptions.Center);
        }

        private void RewardHeader(string title, Rect area, Color color)
        {
            Plate(_body, title, area);
            Label(_body, title, area, 33, color, TextAlignmentOptions.Center);
        }

        private void RewardCell(Rect area, string text, string detail, Sprite icon, Color color, Sprite second = null)
        {
            Transform cell = Plate(_body, text, area).transform;
            Art(cell, "Reward Icon", new Rect(second == null ? 116 : 85, 36, 72, 65), icon, true);
            if (second != null) Art(cell, "Additional Reward", new Rect(151, 36, 66, 65), second, true);
            Label(cell, text, new Rect(9, 106, 286, 54), 31, color, TextAlignmentOptions.Center);
            if (detail != null)
                Label(cell, detail, new Rect(9, 154, 286, 34), 23, Soft, TextAlignmentOptions.Center, false);
        }
    }
}
