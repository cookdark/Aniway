using UnityEngine;

namespace AniWay
{
    /// <summary>시험 화면 위쪽 가운데에 웨이브 진행을 보여 준다: '웨이브 1/2 · 남은 적 3'. 시험용 표시이고 RoomWaves를 읽기만 한다.</summary>
    public class RoomWavesTestDisplay : MonoBehaviour
    {
        [SerializeField] RoomWaves _room;
        [Tooltip("글자 크기(1080p 기준 픽셀)")]
        [SerializeField] int _fontSize = 30;

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || _room == null) return;
            float k = DebugGui.Scale;
            var rect = new Rect(0f, 16f * k, Screen.width, 48f * k);
            DebugGui.Text(rect, Label(), Color.white, _fontSize, TextAnchor.UpperCenter);
        }

        string Label()
        {
            bool english = DebugGui.English;
            if (!_room.IsStarted) return english ? "Enter the room to start" : "방에 들어가면 시작";
            if (_room.IsCleared) return english ? "Room cleared" : "방 클리어";
            int wave = Mathf.Max(1, _room.StartedWaves);   // 고리가 뜨는 순간 번호가 바뀐다. 첫 고리 전에도 1로 보여 준다
            return english
                ? $"Wave {wave}/{_room.WaveCount} · Enemies left {_room.RemainingEnemies}"
                : $"웨이브 {wave}/{_room.WaveCount} · 남은 적 {_room.RemainingEnemies}";
        }
    }
}
