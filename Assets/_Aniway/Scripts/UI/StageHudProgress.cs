using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>HUD 위쪽의 진행 정보: 왼쪽 위 여정과 플레이 시간, 오른쪽 위 방 진행과 오염도, Tab 요약 창.
    /// 그림은 HudSkin에서 상태에 맞게 고른다: 지금 스테이지·지금 방은 노란 테 그림, 아직 가지 않은 방은 어둡게.</summary>
    [DefaultExecutionOrder(220)]
    public sealed class StageHudProgress : MonoBehaviour
    {
        [SerializeField] private StageLabFlow _flow;
        [SerializeField] private BossRoom _bossRoom;
        [SerializeField] private GameObject _player;
        [SerializeField] private StageHudParty _partyHud;
        [SerializeField] private HudSkin _skin;
        [Tooltip("여정 원 3개(1·2·3스테이지)")]
        [SerializeField] private Image[] _journey = new Image[0];
        [Tooltip("방 진행 아이콘 4개(시작·전투·전투·보스) — RoomKinds와 같은 수·같은 순서")]
        [SerializeField] private Image[] _rooms = new Image[0];
        [SerializeField] private TMP_Text _location, _time, _summaryText;
        [SerializeField] private GameObject _summary;
        [Tooltip("아직 가지 않은 방 아이콘에 곱하는 색(어둡게)")]
        [SerializeField] private Color _notVisited = new Color(0.4f, 0.4f, 0.4f, 1f);
        [Tooltip("보스가 약해져 정화할 수 있는 동안 지금 여정 원이 이 밝기까지 깜박인다")]
        [SerializeField] private Color _pulseDim = new Color(0.55f, 0.55f, 0.55f, 1f);
        // 반투명(HudOcclusionFade)이 읽는 위쪽 구석 판: 왼쪽 위 여정 칸 · 오른쪽 위 방 순서 표시
        internal RectTransform[] CornerPanels => new[]
        {
            (RectTransform)_journey[0].transform.parent,
            (RectTransform)_rooms[0].transform.parent,
            (RectTransform)_contamination.transform.parent
        };

        /// <summary>방 진행 아이콘 칸의 종류(스테이지마다 방 4개와 같은 순서). 칸 수는 프리팹의 Rooms 칸 수와 같아야 한다.</summary>
        public static readonly HudSkin.RoomKind[] RoomKinds =
            { HudSkin.RoomKind.Start, HudSkin.RoomKind.Battle, HudSkin.RoomKind.Battle, HudSkin.RoomKind.Boss };
        static readonly string[] RoomNames = { "시작", "전투 1", "전투 2", "보스" };
        internal static string DescribeLocation(StageLabFlow flow) => $"{flow.StageNumber}·{flow.StageName}·{RoomNames[flow.RoomInStage]}";

        private readonly bool[,] _visited = new bool[StageLabFlow.StageCount, RoomKinds.Length];
        private PlayerInputReader _input;
        private PlayerPartyController _party;
        private PlayerFarewellController _farewell;
        private PauseMenuHost _pauseHost;
        private TMP_Text _contamination;
        private int _lastZoneCount = -1, _lastPenalty = -1;
        private bool _wasContaminated;
        public float ElapsedSeconds { get; private set; }

        // 한 프레임에 더하는 판 시간의 최대값. 창이 뒤로 갔다 돌아온 첫 프레임처럼 한 프레임이 길어도 이만큼만 센다
        private const float MaxFrameSeconds = 0.25f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void AddDeveloperMinute() => ElapsedSeconds += 60f;
#endif

        private void Awake()
        {
            _input = _player.GetComponent<PlayerInputReader>();
            _party = _player.GetComponent<PlayerPartyController>();
            _farewell = _player.GetComponent<PlayerFarewellController>();
            _pauseHost = _player.GetComponent<PauseMenuHost>();
            CreateContaminationLabel();
        }

        private void OnDisable() => DebugGui.Covered = false;

        private void LateUpdate()
        {
            int room = _flow.RoomInStage;
            // ESC 창이 열려 있으면 게임 시간 값과 상관없이 멈춘다(게임 시간 0에 더해 두는 두 번째 장치)
            bool paused = _pauseHost != null && _pauseHost.Menu != null && _pauseHost.Menu.IsOpen;
            if (!_flow.IsRunComplete && !_party.IsGameOver && !paused && (Time.timeScale > 0f || _farewell.IsSelecting || _flow.IsChoosingBuff))
                ElapsedSeconds += Mathf.Min(Time.unscaledDeltaTime, MaxFrameSeconds);

            int stage = _flow.StageNumber;
            int mapIndex = room;
            _visited[stage - 1, mapIndex] = true;
            _location.text = DescribeLocation(_flow);
            ShowRooms(mapIndex);
            ShowJourney();

            int seconds = Mathf.FloorToInt(ElapsedSeconds);
            string time = $"{seconds / 60:00}:{seconds % 60:00}";
            _time.transform.parent.gameObject.SetActive(GameSettings.ShowPlayTime);
            _time.text = time;
            ShowContamination(stage);

            bool show = _input.SummaryHeld && !_farewell.IsSelecting && !_flow.IsChoosingBuff;
            _summary.SetActive(show);
            DebugGui.Covered = show;   // 요약 창 위에 머리 위 글자·막대(IMGUI)가 겹쳐 그려지지 않게
            if (show)
                _summaryText.text = $"{_location.text}   ·   {time}\n시작 — 전투 1 — 전투 2 — 보스\n여정  씨앗 {SeedCount()} / 3\n\n{_partyHud.Summary()}";
        }

        private void CreateContaminationLabel()
        {
            var timePanel = (RectTransform)_time.transform.parent;
            var roomPanel = (RectTransform)_location.transform.parent;
            var panel = Instantiate(timePanel, roomPanel, false);
            panel.name = "Contamination";
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
            panel.pivot = new Vector2(0.5f, 1f);
            panel.anchoredPosition = new Vector2(0f, -6f);
            panel.sizeDelta = new Vector2(264f, 44f);

            _contamination = panel.GetComponentInChildren<TMP_Text>(true);
            RectTransform label = _contamination.rectTransform;
            label.anchorMin = Vector2.zero;
            label.anchorMax = Vector2.one;
            var padding = new Vector2(26f, 6f);
            label.offsetMin = padding;
            label.offsetMax = -padding;
            _contamination.fontSize = 24f;
            _contamination.fontSizeMax = 24f;
            _contamination.fontSizeMin = 18f;
            _contamination.enableAutoSizing = true;
            _contamination.textWrappingMode = TextWrappingModes.NoWrap;
            panel.gameObject.SetActive(false);
        }

        private void ShowContamination(int stage)
        {
            StageContamination contamination = _flow.Contamination;
            bool show = stage >= 2 && contamination != null;
            _contamination.transform.parent.gameObject.SetActive(show);
            if (!show) return;

            bool affected = contamination.IsAffected;
            int count = contamination.ZoneCount;
            int penalty = contamination.PenaltyPercent;
            if (count == _lastZoneCount && penalty == _lastPenalty && affected == _wasContaminated) return;
            _lastZoneCount = count;
            _lastPenalty = penalty;
            _wasContaminated = affected;
            _contamination.text = $"오염도 {count}구역  ·  -{penalty}%";
            _contamination.color = affected ? new Color(1f, 0.61f, 0.97f) : Color.white;
        }

        // 지금 방은 노란 테 그림, 지나온 방은 보통 그림, 아직 가지 않은 방은 어둡게
        private void ShowRooms(int current)
        {
            for (int i = 0; i < _rooms.Length; i++)
            {
                _rooms[i].sprite = _skin.Room(RoomKinds[i], i == current);
                _rooms[i].color = _visited[_flow.StageNumber - 1, i] ? Color.white : _notVisited;
            }
        }

        // 1스테이지 원은 보스 결과(정화 → 씨앗, 처치 → 보석), 지금 있는 스테이지는 노란 테 그림
        private void ShowJourney()
        {
            var boss = _flow.CurrentStageBoss.Boss;
            bool weak = boss != null && boss.Health.IsAlive && boss.IsWeakened;
            for (int i = 0; i < _journey.Length; i++)
            {
                bool current = i + 1 == _flow.StageNumber;
                bool? outcome = _flow.Outcome(i + 1);
                var mark = outcome == true ? HudSkin.JourneyMark.Seed :
                    outcome == false ? HudSkin.JourneyMark.Gem : HudSkin.JourneyMark.Empty;
                _journey[i].sprite = _skin.Journey(mark, current);
                _journey[i].color = weak && current
                    ? Color.Lerp(Color.white, _pulseDim, Mathf.PingPong(Time.time * 2f, 1f)) : Color.white;
            }
        }

        private int SeedCount()
        {
            int seeds = 0;
            for (int stage = 1; stage <= StageLabFlow.StageCount; stage++)
                if (_flow.Outcome(stage) == true) seeds++;
            return seeds;
        }
    }
}
