namespace AniWay
{
    internal static class FieldGuideEntries
    {
        internal static readonly string[] Tabs = { "이번 판", "적", "보스", "동물", "환경", "전투·정화" };

        internal static string ElementDescription(Element element) => element switch
        {
            Element.Fire => "화상 · 일정 시간 지속 피해, 다시 걸면 지속 시간 갱신",
            Element.Wind => "넉백 · 적을 밀어 벽 충돌 시 추가 피해 / 보스 경직 게이지를 깎음",
            Element.Poison => "중독 · 다시 걸면 중첩, 중첩이 쌓일수록 지속 피해 증가",
            Element.Water => "젖음 · 일정 시간 적의 이동 속도 감소, 다시 걸면 지속 시간 갱신",
            Element.Earth => "속박 · 적을 제자리에 묶어 이동 제한 / 보스 경직 게이지를 깎음",
            Element.Electric => "마비 · 적의 공격을 끊고 잠시 행동 정지 / 보스 경직 게이지를 깎음",
            _ => ""
        };

        // 파티 칸 속성 툴팁에 붙이는 한 줄. 효과 이름은 아래 DevourDescription과 같은 문구에서 가져온다(한 곳만 고치게).
        internal static string DevourLine(Element element, int poisonStacks)
        {
            string description = DevourDescription(element, poisonStacks);
            if (description.Length == 0) return "";
            string effect = description.Split(" · ")[0];
            return element == Element.Electric
                ? $"포식 스킬 사용 시: 공격 예고 중인 적만 {effect}(피해 없음)"
                : $"포식 스킬 사용 시: 맞은 적마다 {effect}(피해 없음)";
        }

        // 포식 스킬에 더해지는 지금 동물 속성의 효과(PlayerSkillHitContext). 바람은 넉백이 아니라 끌어당김, 전기는 예고 중인 적만.
        internal static string DevourDescription(Element element, int poisonStacks) => element switch
        {
            Element.Fire => "화상 · 일정 시간 지속 피해",
            Element.Wind => "끌어당김 · 맞은 적을 플레이어 쪽으로 끌어옴 / 보스 경직 게이지를 깎음",
            Element.Poison => $"중독 {poisonStacks}중첩 · 중첩이 쌓일수록 지속 피해 증가",
            Element.Water => "젖음 · 일정 시간 적의 이동 속도 감소",
            Element.Earth => "속박 · 적을 제자리에 묶어 이동 제한 / 보스 경직 게이지를 깎음",
            Element.Electric => "마비 · 공격 예고 중인 적만, 공격을 끊고 잠시 행동 정지 / 보스 경직 게이지를 깎음",
            _ => ""
        };

        internal readonly struct Pattern
        {
            internal readonly string Name, Description;
            internal Pattern(string name, string description) { Name = name; Description = description; }
        }

        internal readonly struct Foe
        {
            internal readonly Pattern Basic, Skill, Elite;
            internal readonly bool EliteUpgradesBasic;
            internal readonly string Tip;
            internal Foe(Pattern basic, Pattern skill, Pattern elite, string tip, bool eliteUpgradesBasic = false)
            {
                Basic = basic;
                Skill = skill;
                Elite = elite;
                Tip = tip;
                EliteUpgradesBasic = eliteUpgradesBasic;
            }
        }

        internal static readonly Foe[] Foes =
        {
            new(new("할퀴기", "정면의 가까운 범위를 부채꼴로 할큅니다."),
                new("도약", "예고 지점으로 뛰어들어 착지 원을 공격합니다."),
                new("도약 · 불 장판", "도약한 자리에 잠시 불 장판을 남깁니다."),
                "착지 원을 벗어난 뒤 짧은 빈틈에 반격하세요."),
            new(new("쪼기", "바로 앞의 좁은 범위를 빠르게 쪼아 공격합니다."),
                new("칼바람 질주", "예고한 직선을 따라 빠르게 달려듭니다."),
                new("2연속 칼바람 질주", "첫 질주 뒤 짧게 다시 예고하고 한 번 더 달려듭니다."),
                "돌진선을 옆으로 피하세요. 벽에 부딪히면 반격할 틈이 생깁니다."),
            new(new("독니 저격", "거리를 두고 독니 투사체 한 발을 직선으로 쏩니다."),
                new("독 뿜기", "정면의 좁고 긴 직사각형 범위를 공격합니다."),
                new("독 뿜기 · 독 장판", "독을 뿜은 구간에 잠시 피해 장판을 남깁니다."),
                "독니는 벽이나 기둥으로 막고, 독을 뿜는 방향에서 옆으로 빠지세요."),
            new(new("물방울 포격", "물방울을 포물선으로 날려 착탄 원에 피해를 줍니다."),
                new("껍질 숨기", "껍질로 피해를 줄이고, 다시 나올 때 물결을 일으킵니다."),
                new("껍질 숨기 · 파동 확대", "껍질에서 나온 뒤 더 넓은 범위로 물결을 일으킵니다."),
                "화상과 중독은 껍질을 뚫습니다. 물결이 지나간 뒤 접근하세요."),
            new(new("뿔 올려치기", "정면의 넓은 부채꼴을 뿔로 쓸어 올립니다."),
                new("돌진", "예고 직선을 따라 돌진합니다. 벽에 부딪히면 멈춥니다."),
                new("2연속 돌진", "첫 돌진 뒤 짧게 다시 예고하고 한 번 더 돌진합니다."),
                "돌진을 옆으로 피하고, 벽에 부딪힌 뒤 생기는 빈틈을 노리세요."),
            new(new("3갈래 산탄", "중거리에서 정면으로 세 갈래 탄을 날립니다."),
                new("방전 파동", "가까이 접근한 상대에게 몸 주변으로 전기 파동을 냅니다."),
                new("5갈래 산탄", "더 넓은 부채꼴로 다섯 갈래 탄을 날립니다."),
                "방전 범위 밖에서 공격하고, 산탄 방향이 고정되면 옆으로 비키세요.", eliteUpgradesBasic: true)
        };

        internal readonly struct Terrain
        {
            internal readonly string Name, Region, Location, Condition, Effect, Tip;
            internal Terrain(string name, string region, string location, string condition, string effect, string tip)
            { Name = name; Region = region; Location = location; Condition = condition; Effect = effect; Tip = tip; }
        }

        private const string ContaminationCondition = "누적 플레이 시간 60초마다 생성 목표가 1칸 늘어납니다.";
        private const string ContaminationEffect = "구역에 들어가면 이동 속도와 직접 공격 피해가 감소합니다.";
        private const string ContaminationTip = "보스를 정화하면 생성되는 오염 구역 수를 줄일 수 있습니다.";

        internal const int Contamination = 0, EliteMob = 1, SwampPool = 2;

        internal static readonly Terrain[] Terrains =
        {
            new("오염 구역", "2·3스테이지", "2스테이지 늪지대와 3스테이지 사막의 방 안 지면",
                ContaminationCondition, ContaminationEffect, ContaminationTip),
            new("엘리트 잡몹", "2·3스테이지", "2스테이지 늪지대와 3스테이지 사막의 전투 구역",
                "일반 잡몹과 함께 전투에 등장합니다.", "일반 잡몹보다 강화된 공격 패턴을 사용합니다.",
                "적 탭에서 엘리트를 선택하면 동물별 공격 패턴을 볼 수 있습니다."),
            new("늪지대 웅덩이", "2스테이지 · 늪지대", "늪지대의 길과 방 둘레 물가",
                "늪의 땅 타일 가장자리와 통로 사이에 배치됩니다.", "걸어서 건널 수 없는 장애물입니다.",
                "대시나 도약으로 웅덩이를 넘어 마른 땅에 착지하세요."),
            new("진흙장판", "2스테이지 · 늪지대", "늪지대의 오염된 악어 보스 방",
                "악어가 던진 진흙 덩어리가 바닥에 떨어지면 생깁니다.", "위에 서 있으면 이동 속도가 25% 감소합니다.",
                "매복 예고로 장판이 깜빡이면 폭발 범위에서 벗어나세요."),
            new("모래 파도", "3스테이지 · 사막", "사막의 오염된 전갈 보스 방",
                "보스전 중 벽 쪽에서 잠깐 예고한 뒤 방을 가로질러 이동합니다.", "움직이는 모래 능선에 닿으면 피해를 받습니다.",
                "앞쪽 모래 알갱이로 방향을 읽고 능선의 경로를 피하세요.")
        };

        internal static readonly string[] BossNames = { "연구원", "오염된 악어", "오염된 전갈" };
        internal static readonly string[] BossRegions = { "1스테이지 · 실험실", "2스테이지 · 늪지대", "3스테이지 · 사막" };
    }
}
