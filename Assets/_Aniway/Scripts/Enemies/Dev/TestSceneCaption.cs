using UnityEngine;

namespace AniWay
{
    /// <summary>시험 화면 오른쪽 위에 늘 보이는 안내: '임시 도형 · 시험 씬 · 플레이어 연결 전'(진짜 플레이어를 놓은 씬에서는 뒷말을 뺀다).
    /// 영상을 보는 사람이 완성된 게임 화면으로 오해하지 않게 한다. 끄는 키는 없다.
    /// '영어로' 칸을 켜면 시험 화면의 모든 글자가 영어로 바뀐다(한글이 깨져 보일 때).</summary>
    public class TestSceneCaption : MonoBehaviour
    {
        [Tooltip("한글이 깨져 보이면 켠다(시험 화면 글자를 모두 영어로)")]
        [SerializeField] bool _english;
        [Tooltip("시험 대역 대신 진짜 플레이어(PlayerBase)를 놓은 씬이면 켠다")]
        [SerializeField] bool _playerLinked;
        [Tooltip("글자 크기(1080p 기준 픽셀)")]
        [SerializeField] int _fontSize = 22;

        void Update() => DebugGui.English = _english;   // 플레이 중에 칸을 바꿔도 바로 따른다

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = DebugGui.Scale;
            string text = _english ? "Placeholder shapes · Test scene" : "임시 도형 · 시험 씬";
            if (!_playerLinked) text += _english ? " · Player not connected" : " · 플레이어 연결 전";
            var rect = new Rect(Screen.width - 920f * k, 16f * k, 900f * k, 40f * k);
            DebugGui.Text(rect, text, new Color(1f, 1f, 1f, 0.9f), _fontSize, TextAnchor.UpperRight);
        }
    }
}
