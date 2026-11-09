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
        private PlayerBuffs _buffs;
        private bool _buffDone;
        private StageLabRoom _bossRoom;
        private int _roomIndex;
        public int CurrentRoomIndex => _roomIndex;
        public StageLabRoom CurrentRoom => _rooms[_roomIndex];
        public bool IsChoosingBuff => _buffs != null && _buffs.IsChoosing;

        private void Awake()
        {
            _party = _player.GetComponent<PlayerPartyController>();
            _farewell = _player.GetComponent<PlayerFarewellController>();
            _buffs = _player.GetComponent<PlayerBuffs>();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            gameObject.AddComponent<StageDeveloperPanel>().Connect(this, _rooms, _player);
#endif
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
            if (body != _player || !_bossRoom.IsBossHandled || _farewell.IsSelecting || IsChoosingBuff ||
                _farewell.CompletedStage != 0 || !_party.IsReady || _party.IsGameOver) return;

            // 음식을 주운 뒤 출구 앞에 오면 회복하고, 버프 → 작별 순서로 고릅니다. 선택이 끝날 때까지 문은 잠겨 있습니다.
            _farewell.TryPrepareStageRecovery(1);
            // 버프 창과 후보군은 플레이어의 PlayerBuffs가 가지고 있습니다. 없으면 바로 작별 창을 엽니다.
            if (!_buffDone && _buffs != null && _buffs.TryOpenSelection(1, OnBuffChosen)) return;
            _farewell.TryOpenFarewellSelection(1);
        }

        private void OnBuffChosen()
        {
            _buffDone = true;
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
    }
}
