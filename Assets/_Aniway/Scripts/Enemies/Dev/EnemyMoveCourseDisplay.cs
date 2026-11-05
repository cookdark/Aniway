using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>이동 시험 코스 화면 표시: 위쪽 가운데에 끼임·막힌 탄·벽 박힘의 수와, 마지막 방에 도착한 적을 보여 준다. 시험용이고 읽기만 한다.</summary>
    public class EnemyMoveCourseDisplay : MonoBehaviour
    {
        [Tooltip("x가 이 값을 넘으면 마지막 방에 도착한 것으로 친다")]
        [SerializeField] float _goalMinX = 12f;
        [SerializeField] int _fontSize = 24;

        readonly List<string> _arrived = new List<string>();

        void Awake() => EnemyMoveLog.Verbose = true;

        void Update()
        {
            foreach (EnemyBrain enemy in EnemyBrain.All)
            {
                if (enemy.Position.x < _goalMinX || _arrived.Contains(enemy.Data.DisplayName)) continue;
                _arrived.Add(enemy.Data.DisplayName);
                Debug.Log($"[도착] {enemy.Data.DisplayName} — {Time.timeSinceLevelLoad:0.0}초");
            }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = DebugGui.Scale;
            string counts = $"끼임 {EnemyMoveLog.StuckCount} · 막힌 탄 {EnemyMoveLog.BlockedShotCount} · 벽 박힘 {EnemyMoveLog.ChargeWallHitCount}";
            DebugGui.Text(new Rect(0f, 16f * k, Screen.width, 40f * k), counts, Color.white, _fontSize, TextAnchor.UpperCenter);
            string arrived = $"마지막 방 도착 {_arrived.Count}: {string.Join(" · ", _arrived)}";
            DebugGui.Text(new Rect(0f, 52f * k, Screen.width, 40f * k), arrived, Color.white, _fontSize - 4, TextAnchor.UpperCenter);
        }
    }
}
