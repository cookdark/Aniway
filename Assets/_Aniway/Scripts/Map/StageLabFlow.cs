using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(150)]
    public sealed class StageLabFlow : MonoBehaviour
    {
        public const int StageCount = 3;
        public const int RoomsPerStage = 4;
        private static readonly string[] StageNames = { "실험실", "늪", "사막" };

        [SerializeField] private StageLabRoom[] _rooms;
        [SerializeField] private Rigidbody2D _player;
        [SerializeField] private Camera _camera;
        [SerializeField, Min(1f)] private float _viewHalfHeight = 5.625f;
        [SerializeField, Min(0f)] private float _verticalCameraMargin = 3f;
        [SerializeField] private StageRunResult _result;

        private PlayerPartyController _party;
        private PlayerFarewellController _farewell;
        private PlayerBuffs _buffs;
        private AchievementRun _achievements;
        private readonly bool[] _buffDone = new bool[StageCount - 1];
        private int _roomIndex;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private int _developerDestination;
#endif
        public int CurrentRoomIndex => _roomIndex;
        public int StageNumber => _roomIndex / RoomsPerStage + 1;
        public int RoomInStage => _roomIndex % RoomsPerStage;
        public StageLabRoom CurrentRoom => _rooms[_roomIndex];
        public bool IsChoosingBuff => _buffs != null && _buffs.IsChoosing;
        public bool IsRunComplete { get; private set; }
        public string StageName => StageNames[StageNumber - 1];
        public BossRoom CurrentStageBoss => BossRoomAt(StageNumber).Boss;
        public bool? Outcome(int stage)
        {
            StageLabRoom room = BossRoomAt(stage);
            return room.IsBossHandled ? room.IsBossPurified : null;
        }

        private StageLabRoom BossRoomAt(int stage) => _rooms[stage * RoomsPerStage - 1];

        private void Awake()
        {
            _party = _player.GetComponent<PlayerPartyController>();
            _farewell = _player.GetComponent<PlayerFarewellController>();
            _buffs = _player.GetComponent<PlayerBuffs>();
            _achievements = _player.gameObject.AddComponent<AchievementRun>();
            _achievements.Connect(_rooms);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            gameObject.AddComponent<StageDeveloperPanel>().Connect(this, _rooms, _player);
#endif
        }

        private void OnEnable()
        {
            for (int stage = 1; stage <= StageCount; stage++)
                BossRoomAt(stage).Exit.Approached += OnBossExitApproached;
            _farewell.Completed += OnFarewellCompleted;
        }

        private void OnDisable()
        {
            for (int stage = 1; stage <= StageCount; stage++)
                BossRoomAt(stage).Exit.Approached -= OnBossExitApproached;
            if (_farewell != null) _farewell.Completed -= OnFarewellCompleted;
        }

        private void OnBossExitApproached(StageLabExit exit, Rigidbody2D body)
        {
            int stage = StageNumber;
            StageLabRoom room = BossRoomAt(stage);
            if (body != _player || exit != room.Exit || !room.IsBossHandled || _farewell.IsSelecting || IsChoosingBuff ||
                _farewell.CompletedStage != stage - 1 || !_party.IsReady || _party.IsGameOver || IsRunComplete) return;

            if (stage == StageCount) TryFinishRun();
            else OpenStageRewards(stage);
        }

        private void TryFinishRun()
        {
            if (SceneFader.IsBusy || Time.timeScale <= 0f) return;

            IsRunComplete = true;
            int seeds = 0;
            for (int stage = 1; stage <= StageCount; stage++)
                if (Outcome(stage) == true) seeds++;
            _achievements.Finish(seeds, _result.ElapsedSeconds);
            _result.Open(seeds);
        }

        private void OpenStageRewards(int stage)
        {
            // 버프가 연결된 스테이지만 후보를 먼저 보여 줍니다.
            _farewell.TryPrepareStageRecovery(stage);
            if (!_buffDone[stage - 1] && _buffs != null && _buffs.TryOpenSelection(stage, () => OnBuffChosen(stage))) return;
            _farewell.TryOpenFarewellSelection(stage);
        }

        private void OnBuffChosen(int stage)
        {
            _buffDone[stage - 1] = true;
            _farewell.TryOpenFarewellSelection(stage);
        }

        private void OnFarewellCompleted(PlayerFarewellRecord record) => BossRoomAt(record.Stage).OpenExit();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 개발자 이동으로 건너뛴 보스를 정화로 기록할지(정화 엔딩 시험용). 끄면 처치로 기록합니다.
        internal bool DeveloperSkipAsPurified { get; set; }

        internal bool CanTravelForDeveloper(int targetStage) =>
            targetStage > StageNumber && targetStage <= StageCount &&
            _developerDestination == 0 && !IsRunComplete && _party.IsReady && !_party.IsGameOver &&
            !_farewell.IsSelecting && !IsChoosingBuff;

        internal void BeginDeveloperTravel(int targetStage)
        {
            if (CanTravelForDeveloper(targetStage)) _developerDestination = targetStage;
        }

        internal void MovePlayerForDeveloper(StageLabRoom room)
        {
            _player.GetComponent<PlayerMovement>().CancelCurrentMotion();
            _player.position = room.Arrival;
            _player.transform.position = room.Arrival;
            Physics2D.SyncTransforms();
        }

        private void ContinueDeveloperTravel()
        {
            if (_developerDestination == 0 || _farewell.IsSelecting || IsChoosingBuff) return;

            int stage = _farewell.CompletedStage + 1;
            if (stage >= _developerDestination)
            {
                MovePlayerForDeveloper(_rooms[(_developerDestination - 1) * RoomsPerStage]);
                _developerDestination = 0;
                return;
            }

            // 건너뛴 전투를 닫고 실제 보상과 작별 창을 순서대로 엽니다.
            int start = (stage - 1) * RoomsPerStage;
            for (int i = start; i < start + RoomsPerStage - 1; i++)
                if (_rooms[i].Waves != null) _rooms[i].Waves.SkipForDeveloper();   // 시작 방은 웨이브가 없다

            StageLabRoom bossRoom = BossRoomAt(stage);
            if (!bossRoom.IsBossHandled)
            {
                bossRoom.Boss.SkipForDeveloper();
                if (DeveloperSkipAsPurified) bossRoom.MarkBossPurified();   // 정화의 씨앗 +1
                else bossRoom.MarkBossHandled();
            }

            OpenStageRewards(stage);
        }
#endif

        private float CameraRightLimit(int roomIndex)
        {
            StageLabRoom room = _rooms[roomIndex];
            float right = room.Center.x + room.SizeWithWalls.x * 0.5f;
            if (room.Exit != null) right = Mathf.Min(right, room.Exit.CameraRightEdge);
            if (roomIndex + 1 < _rooms.Length)
                right = Mathf.Min(right, _rooms[roomIndex + 1].transform.position.x - 0.05f);
            return right;
        }

        private void UpdateSwampCamera(Vector2 position)
        {
            // Switch only the camera after an open exit is crossed. Gameplay/HUD
            // room selection retains its original floor-based transition point.
            int cameraRoomIndex = _roomIndex;
            while (cameraRoomIndex + 1 < _rooms.Length && _rooms[cameraRoomIndex].Exit != null &&
                _rooms[cameraRoomIndex].Exit.IsOpen && position.x >= CameraRightLimit(cameraRoomIndex) - 0.3f)
                cameraRoomIndex++;
            StageLabRoom cameraRoom = _rooms[cameraRoomIndex];
            Vector2 center = cameraRoom.Center;
            Vector2 half = cameraRoom.SizeWithWalls * 0.5f;
            // Stop at the exit artwork instead of exposing its outgoing passage.
            float left = center.x - half.x, right = CameraRightLimit(cameraRoomIndex);
            const float neighborInset = 0.05f;
            if (cameraRoomIndex > 0)
            {
                StageLabRoom previous = _rooms[cameraRoomIndex - 1];
                float previousFloorRight = previous.Center.x * 2f - previous.transform.position.x;
                left = Mathf.Max(Mathf.Min(left, CameraRightLimit(cameraRoomIndex - 1) - 0.3f),
                    previousFloorRight + neighborInset);
            }
            // Clamp the complete viewport to the floor plus this fixed margin.
            // HUD bands must not extend the camera beyond the wall exterior.
            float verticalHalf = center.y - cameraRoom.transform.position.y + _verticalCameraMargin;
            float height = Mathf.Min(_viewHalfHeight, verticalHalf, (right - left) * 0.5f / _camera.aspect);
            _camera.orthographicSize = height;
            Vector2 view = new Vector2(height * _camera.aspect, height);
            float low = center.y - verticalHalf + height, high = center.y + verticalHalf - height;
            _camera.transform.position = new Vector3(
                Mathf.Clamp(position.x, left + view.x, right - view.x),
                low <= high ? Mathf.Clamp(position.y, low, high) : (low + high) * 0.5f,
                _camera.transform.position.z);
        }

        private void LateUpdate()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ContinueDeveloperTravel();
#endif
            // 몸체가 화면에 그려지는 보간 위치에 맞춰 카메라와 방 표시를 갱신합니다.
            Vector2 position = _player.transform.position;
            _roomIndex = 0;
            for (int i = 1; i < _rooms.Length && position.x >= _rooms[i].transform.position.x - 0.5f; i++)
                _roomIndex = i;

            if (StageNumber == 2)
            {
                UpdateSwampCamera(position);
                return;
            }

            Vector2 center = CurrentRoom.Center;
            Vector2 half = CurrentRoom.SizeWithWalls * 0.5f;
            // 화면 끝 UI 띠만큼 벽 너머로 더 간다(아래 = 파티·스킬 칸, 위 = 웨이브 띠 등 위쪽 판, 모든 방 같음) → 벽에 붙어도 UI에 안 가려진다
            float below = HudScreenBands.Bottom, above = HudScreenBands.Top;
            float height = Mathf.Min(_viewHalfHeight, half.y + (below + above) * 0.5f, half.x / _camera.aspect);
            _camera.orthographicSize = height;
            Vector2 view = new Vector2(height * _camera.aspect, height);
            Vector2 travel = Vector2.Max(Vector2.zero, half - view);
            Vector2 offset = position - center;
            float low = center.y - half.y - below + height, high = center.y + half.y + above - height;
            _camera.transform.position = new Vector3(
                center.x + Mathf.Clamp(offset.x, -travel.x, travel.x),
                low <= high ? Mathf.Clamp(position.y, low, high) : (low + high) * 0.5f,
                _camera.transform.position.z);
        }
    }
}
