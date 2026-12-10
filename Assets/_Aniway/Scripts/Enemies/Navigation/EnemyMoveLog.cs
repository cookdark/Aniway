using UnityEngine;

namespace AniWay
{
    /// <summary>벽 문제의 기록. 끼임과 끼임 구조는 늘 Console에 적는다. 막힌 탄과 벽 박힘은 시험 코스에서만 적고, 시험 화면이 수를 보여 준다.</summary>
    public static class EnemyMoveLog
    {
        /// <summary>시험 코스에서만 켠다: 막힌 탄과 벽 박힘도 Console에 적는다.</summary>
        public static bool Verbose;

        public static int StuckCount { get; private set; }
        public static int RescueCount { get; private set; }
        public static int BlockedShotCount { get; private set; }
        public static int ChargeWallHitCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Verbose = false;
            StuckCount = RescueCount = BlockedShotCount = ChargeWallHitCount = 0;
        }

        public static void Stuck(string enemy, Vector2 position, float seconds, float fieldOnlySeconds)
        {
            StuckCount++;
            Debug.Log($"[끼임] {enemy} {position} — {seconds:0.#}초 동안 벽에 닿은 채 못 움직여서 {fieldOnlySeconds:0.#}초 동안 거리 지도만 따라간다");
        }

        public static void Rescued(string enemy, Vector2 from, Vector2 to, bool moved)
        {
            RescueCount++;
            if (moved) Debug.Log($"[끼임 구조] {enemy} {from} → {to} — 오래 못 움직여서 가까운 빈칸으로 옮겼다");
            else Debug.LogWarning($"[끼임 구조] {enemy} {from} — 오래 못 움직이는데 가까이에 옮길 칸이 없다(맵의 틈을 확인)");
        }

        public static void BlockedShot(string attack, Vector2 position)
        {
            BlockedShotCount++;
            if (Verbose) Debug.Log($"[막힌 탄] {attack} {position}");
        }

        public static void ChargeWallHit(string enemy, string attack, Vector2 position)
        {
            ChargeWallHitCount++;
            if (Verbose) Debug.Log($"[벽 박힘] {enemy} · {attack} {position}");
        }
    }
}
