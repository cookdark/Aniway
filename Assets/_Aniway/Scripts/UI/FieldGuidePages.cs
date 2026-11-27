using TMPro;
using UnityEngine;

namespace AniWay
{
    internal sealed partial class FieldGuideWindow
    {
        private void DrawAnimals()
        {
            Split();
            int count = _art.Animals.Length;
            for (int i = 0; i < count; i++)
            {
                int row = i;
                ChooseRow(_art.Animals[i].Animal.DisplayName, null, Portrait(_art.Animals[i]),
                    new Rect(171, 284 + 106 * i, 351, 94), _animal == i, () => { _animal = row; DrawPage(); });
            }

            AnimalCardData card = _art.Animals[_animal];
            var element = _art.Palette.Find(card.Animal.Element);
            Color color = element?.Color ?? Gold;
            string elementName = element?.DisplayName ?? StageHudParty.ElementName(card.Animal.Element);
            Heading(card.Animal.DisplayName, elementName, color, 110, element?.Icon);
            Banner(new Rect(608, 350, 1125, 210), _art.Illustration("Animals", _animal, count));
            Detail(578, "속성", elementName, FieldGuideEntries.ElementDescription(card.Animal.Element), element?.Icon, color);
            Detail(697, "스킬", card.SkillName, card.SkillLine, card.SkillIcon, color);
            Detail(816, "습성", card.TraitName, card.TraitLine, card.TraitIcon, color);
        }

        private void Detail(float y, string label, string title, string description, Sprite icon, Color color)
        {
            Transform row = Plate(_body, label, new Rect(608, y, 1125, 108)).transform;
            Art(row, "Icon", new Rect(19, 26, 56, 56), icon, true);
            Label(row, label, new Rect(90, 0, 170, 108), 31, Cream);
            Art(row, "Divider", new Rect(282, 16, 1, 76), null, tint: Bronze);
            Label(row, title, new Rect(310, 10, 774, 39), 31, color);
            Label(row, description, new Rect(311, 47, 782, 44), 27, Soft, bold: false);
        }

        private void DrawEnemies()
        {
            Split();
            EnemyFilter(false, 171);
            EnemyFilter(true, 350);
            int count = _art.Animals.Length;
            for (int i = 0; i < count; i++)
            {
                int row = i;
                ChooseRow(_art.Animals[i].Animal.DisplayName, null, Portrait(_art.Animals[i], true),
                    new Rect(171, 347 + 96 * i, 351, 84), _enemy == i, () => { _enemy = row; DrawPage(); });
            }

            Heading(_art.Animals[_enemy].Animal.DisplayName, _elite ? "엘리트" : "일반", _elite ? Purple : Gold, _elite ? 114 : 94);
            Banner(new Rect(608, 350, 1125, 211), _art.Illustration(_elite ? "Elites" : "Enemies", _enemy, count));
            Label(_body, "공격 패턴", new Rect(612, 568, 700, 47), 33, Gold);
            Rule(_body, 612, 617, 1118);
            FieldGuideEntries.Foe entry = FieldGuideEntries.Foes[_enemy];
            int attack = (_enemy + (_elite ? count : 0)) * 2;
            Attack(632, entry.First, attack, Cream);
            Attack(732, _elite ? entry.Elite : entry.Second, attack + 1, _elite ? Purple : Cream);
            LineItem(new Rect(608, 832, 1125, 99), "대응 팁", entry.Tip, Gold);
        }

        private void EnemyFilter(bool elite, float x)
        {
            string text = elite ? "엘리트" : "일반";
            string face = _elite == elite ? (elite ? "EliteSelected" : "RowSelected") : "Row";
            var button = Press(_body, text, new Rect(x, 278, 172, 52), _art.Image(face), _art.Image("RowHover"),
                () => { _elite = elite; DrawPage(); }, sliced: true);
            Label(button.transform, text, new Rect(0, 0, 172, 52), 29, _elite == elite ? (elite ? Purple : Gold) : Soft, TextAlignmentOptions.Center);
        }

        private void Attack(float y, FieldGuideEntries.Pattern entry, int icon, Color color)
        {
            Transform row = Plate(_body, entry.Name, new Rect(608, y, 1125, 88)).transform;
            Art(row, "Attack Icon", new Rect(14, 10, 69, 68), _art.Illustration("Attacks", icon, _art.Animals.Length * 4), true);
            Label(row, entry.Name, new Rect(99, 7, 970, 38), 31, color);
            Label(row, entry.Description, new Rect(100, 43, 994, 38), 26, Soft, bold: false);
        }

        private void DrawTerrain()
        {
            Split();
            FieldGuideEntries.Terrain[] entries = FieldGuideEntries.Terrains;
            for (int i = 0; i < entries.Length; i++)
            {
                int row = i;
                ChooseRow(entries[i].Name, entries[i].Region, _art.Illustration("TerrainThumbs", i, entries.Length),
                    new Rect(171, 281 + i * 132, 351, 113), _terrain == i, () => { _terrain = row; DrawPage(); });
            }

            FieldGuideEntries.Terrain entry = entries[_terrain];
            Color color = _terrain < 2 ? Purple : _terrain == 2 ? Mint : Gold;
            Heading(entry.Name, entry.Region, color, 240);
            Banner(new Rect(608, 350, 1125, 311), _art.Illustration("Terrain", _terrain, entries.Length));
            LineItem(new Rect(608, 676, 1125, 58), "등장 지형", entry.Location, color);
            LineItem(new Rect(608, 740, 1125, 58), "발생 조건", entry.Condition, Gold);
            LineItem(new Rect(608, 804, 1125, 58), "효과", entry.Effect, Gold);
            LineItem(new Rect(608, 868, 1125, 58), "대응 팁", entry.Tip, Gold);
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
                Banner(new Rect(x + 12, 289, 484, 163), _art.Illustration("Bosses", i, names.Length));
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
            IllustrationCard(new Rect(536, 601, 362, 272), "정화", "Purify", "약해진 적", Mint);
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
            RewardCell(new Rect(1434, 673, 304, 208), $"오염 구역 −{StageContamination.ZonesRemovedPerPurification}칸", null, _art.Pillar, Mint);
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
