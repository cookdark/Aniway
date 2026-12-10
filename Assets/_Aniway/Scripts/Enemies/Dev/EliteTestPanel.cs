using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>개발자 엘리트 창(fn+F12): 6종 중 하나를 골라 지금 있는 방에 엘리트로 바로 부른다 — 강화 6종을 차례로 시험하는 도구.
    /// 씬·프리팹에 두지 않고 실행 중에 스스로 생긴다(에디터·개발 빌드에서만). 부른 적은 웨이브 수에 안 들어가서 문·방 클리어와 상관없다.
    /// 스테이지 배율은 플레이어가 서 있는 전투 방의 것을 쓴다(전투 방 밖이면 ×1).</summary>
    public sealed class EliteTestPanel : MonoBehaviour
    {
        const float SpawnDistance = 4f;   // 플레이어에게서 이만큼 떨어진 빈칸에 부른다(시험값)
        const int SearchCells = 4;

        bool _open;
        GUIStyle _button;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (!Debug.isDebugBuild) return;
            var go = new GameObject("EliteTestPanel");
            DontDestroyOnLoad(go);
            go.AddComponent<EliteTestPanel>();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f12Key.wasPressedThisFrame) _open = !_open;
        }

        void OnGUI()
        {
            if (!_open) return;
            EliteRules rules = EliteRules.Load();
            float k = DebugGui.Scale;
            if (_button == null) _button = new GUIStyle(GUI.skin.button);
            _button.fontSize = Mathf.RoundToInt(20f * k);

            var area = new Rect(24f * k, 140f * k, 420f * k, 300f * k);
            DebugGui.Box(area, new Color(0f, 0f, 0f, 0.75f));
            DebugGui.Text(new Rect(area.x + 14f * k, area.y + 8f * k, area.width, 36f * k), "엘리트 부르기 · fn+F12", rules.MarkColor, 22, TextAnchor.MiddleLeft);
            RoomWaves room = RoomAt(PlayerPosition());
            float stage = room != null && room.StageDifficulty != null ? room.StageDifficulty.HpMultiplier : 1f;
            DebugGui.Text(new Rect(area.x + 14f * k, area.y + 44f * k, area.width, 28f * k),
                $"이 방 HP ×{stage:0.0#} · 엘리트 ×{rules.HpMultiplier:0.0#}", Color.white, 16, TextAnchor.MiddleLeft);
            if (rules.Roster == null)
            {
                DebugGui.Text(new Rect(area.x + 14f * k, area.y + 90f * k, area.width, 60f * k), "적 표가 없다 — 메뉴 AniWay → 엘리트 규칙 만들기", Color.yellow, 16, TextAnchor.UpperLeft);
                return;
            }
            for (int i = 0; i < rules.Roster.Entries.Length; i++)
            {
                EnemyBrain prefab = rules.Roster.Entries[i].Enemy;
                if (prefab == null || prefab.Data == null) continue;
                var cell = new Rect(area.x + (14f + 200f * (i % 2)) * k, area.y + (84f + 70f * (i / 2)) * k, 190f * k, 60f * k);
                if (GUI.Button(cell, prefab.Data.DisplayName, _button)) Spawn(prefab, room);
            }
        }

        static Vector2 PlayerPosition()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            return player != null ? (Vector2)player.transform.position : Vector2.zero;
        }

        // 플레이어가 서 있는 전투 방(웨이브 상자 안). 없으면 null
        static RoomWaves RoomAt(Vector2 point)
        {
            foreach (RoomWaves room in FindObjectsByType<RoomWaves>(FindObjectsSortMode.None))
                if (room.TryGetComponent(out BoxCollider2D box) && box.OverlapPoint(point)) return room;
            return null;
        }

        static void Spawn(EnemyBrain prefab, RoomWaves room)
        {
            Vector2 player = PlayerPosition();
            Vector2 spot = FreeSpot(prefab, player);
            EnemyBrain enemy = Instantiate(prefab, spot, Quaternion.identity);
            if (room != null) enemy.ApplySpawnDifficulty(room.StageDifficulty);
            EliteEnemy.Make(enemy);
            int hp = enemy.TryGetComponent(out EnemyHealth health) ? health.MaxHp : 0;
            Debug.Log($"[엘리트] 시험으로 부름: {enemy.Data.DisplayName} {spot} — 최대 HP {hp}");
        }

        // 방 가운데 쪽으로 SpawnDistance 떨어진 곳 둘레에서, 거리 지도 숫자가 있는(플레이어와 걸어서 이어진) 칸 중 가장 가까운 칸
        static Vector2 FreeSpot(EnemyBrain prefab, Vector2 player)
        {
            NavGrid grid = NavGrid.Find(player);
            if (grid == null) return player + Vector2.right * SpawnDistance;
            Vector2 center = grid.Origin + new Vector2(grid.Cols, grid.Rows) * (grid.CellSize * 0.5f);
            Vector2 toCenter = center - player;
            Vector2 wanted = player + (toCenter.sqrMagnitude > 0.01f ? toCenter.normalized : Vector2.right) * SpawnDistance;
            var rules = prefab.Data.MoveRules;
            int steps = grid.WallStepsFor(rules.ClassRadiusOf(prefab.Data.BodyRadius) + rules.BodyClearance);
            grid.UpdateField(player, steps);
            bool found = EnemyRescue.TryFindSpot(grid, wanted, steps, SearchCells,
                p => Vector2.Distance(p, player) >= SpawnDistance - 1f, out Vector2 spot);
            return found ? spot : wanted;
        }
    }
}
