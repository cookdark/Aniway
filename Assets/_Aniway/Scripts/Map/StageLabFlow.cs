using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(150)]
    public sealed class StageLabFlow : MonoBehaviour
    {
        [SerializeField] private StageLabRoom[] _rooms;
        [SerializeField] private Rigidbody2D _player;
        [SerializeField] private Camera _camera;
        [SerializeField, Min(1f)] private float _viewHalfHeight = 5.625f;

        private PlayerPartyController _party;
        private PlayerFarewellController _farewell;
        private StageLabRoom _bossRoom;
        private int _roomIndex;
        public StageLabRoom CurrentRoom => _rooms[_roomIndex];

        private void Awake()
        {
            _party = _player.GetComponent<PlayerPartyController>();
            _farewell = _player.GetComponent<PlayerFarewellController>();
            foreach (StageLabRoom room in _rooms)
                if (room.Boss != null) _bossRoom = room;
        }

        private void OnEnable()
        {
            if (_bossRoom != null) _bossRoom.Exit.Approached += OnBossExitApproached;
            _farewell.Completed += OnFarewellCompleted;
        }

        private void OnDisable()
        {
            if (_bossRoom != null) _bossRoom.Exit.Approached -= OnBossExitApproached;
            if (_farewell != null) _farewell.Completed -= OnFarewellCompleted;
        }

        private void OnBossExitApproached(StageLabExit exit, Rigidbody2D body)
        {
            if (body != _player || !_bossRoom.IsBossHandled || _farewell.IsSelecting ||
                _farewell.CompletedStage != 0 || !_party.IsReady || _party.IsGameOver) return;

            // 음식을 주운 뒤 출구 앞에 오면 회복하고, 선택이 끝날 때까지 문은 잠겨 있습니다.
            _farewell.TryPrepareStageRecovery(1);
            _farewell.TryOpenFarewellSelection(1);
        }

        private void OnFarewellCompleted(PlayerFarewellRecord record)
        {
            if (record.Stage == 1 && _bossRoom != null) _bossRoom.OpenExit();
        }

        private void LateUpdate()
        {
            // 몸체가 화면에 그려지는 보간 위치에 맞춰 카메라와 방 표시를 갱신합니다.
            Vector2 position = _player.transform.position;
            _roomIndex = 0;
            for (int i = 1; i < _rooms.Length && position.x >= _rooms[i].transform.position.x - 0.5f; i++)
                _roomIndex = i;

            Vector2 center = CurrentRoom.Center;
            Vector2 half = CurrentRoom.SizeWithWalls * 0.5f;
            float height = Mathf.Min(_viewHalfHeight, half.y, half.x / _camera.aspect);
            _camera.orthographicSize = height;
            Vector2 view = new Vector2(height * _camera.aspect, height);
            Vector2 travel = Vector2.Max(Vector2.zero, half - view);
            Vector2 offset = position - center;
            _camera.transform.position = new Vector3(
                center.x + Mathf.Clamp(offset.x, -travel.x, travel.x),
                center.y + Mathf.Clamp(offset.y, -travel.y, travel.y),
                _camera.transform.position.z);
        }

        private void OnGUI()
        {
            float scale = Mathf.Max(0.55f, Screen.height / 1080f);
            DebugGui.TextAt(new Vector2(Screen.width * 0.5f, 26f * scale), RoomStatus(), Color.white, 24);
            if (_farewell.IsSelecting) DrawFarewell(scale);
        }

        private string RoomStatus()
        {
            RoomWaves waves = CurrentRoom.Waves;
            if (waves != null)
                return waves.IsCleared ? CurrentRoom.DisplayName + " · 방 클리어 · 오른쪽 출구"
                    : $"{CurrentRoom.DisplayName} · 웨이브 {waves.StartedWaves}/{waves.WaveCount} · 남은 적 {waves.RemainingEnemies}";
            BossRoom boss = CurrentRoom.Boss;
            if (boss != null)
            {
                if (CurrentRoom.Exit.IsOpen) return "작별 완료 · 오른쪽 문으로 이동";
                if (CurrentRoom.IsBossHandled) return "연구원 처리 완료 · 음식을 챙기고 오른쪽 출구로";
                if (boss.Boss != null) return $"연구원 · HP {boss.Boss.Health.Hp}/{boss.Boss.Health.MaxHp}";
            }
            return CurrentRoom.DisplayName;
        }

        private void DrawFarewell(float scale)
        {
            float width = Mathf.Min(530f * scale, Screen.width - 24f);
            float x = (Screen.width - width) * 0.5f;
            float y = (Screen.height - 245f * scale) * 0.5f;
            DebugGui.Box(new Rect(x, y, width, 245f * scale), new Color(0.09f, 0.12f, 0.16f, 0.96f));
            DebugGui.Text(new Rect(x, y, width, 52f * scale), "작별할 동물을 고르세요", Color.white, 25, TextAnchor.MiddleCenter);
            var button = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(19f * scale) };
            for (int i = 0; i < 3; i++)
            {
                if (!_party.IsPlayable(i)) continue;
                float row = y + (60f + i * 55f) * scale;
                string animal = $"{i + 1}. {_party.GetState(i).Data.DisplayName}";
                DebugGui.Text(new Rect(x + 14f * scale, row, width * 0.45f, 38f * scale),
                    animal, Color.white, 22, TextAnchor.MiddleLeft);
                float actionWidth = width * 0.24f;
                if (GUI.Button(new Rect(x + width * 0.48f, row, actionWidth, 38f * scale), "귀향", button))
                {
                    _farewell.TryConfirmHomecoming(i);
                    return;
                }
                if (GUI.Button(new Rect(x + width * 0.74f, row, actionWidth, 38f * scale), "포식", button))
                {
                    _farewell.TryConfirmConsumption(i);
                    return;
                }
            }
        }
    }
}
