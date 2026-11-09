using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>HUD 위쪽의 진행 정보: 왼쪽 위 여정(스테이지 결과 원 3개), 오른쪽 위 방 진행(제목 + 방 아이콘 5개) · 플레이 시간, Tab 요약 창.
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
        [Tooltip("방 진행 아이콘 5개(시작·전투·전투·이벤트·보스)")]
        [SerializeField] private Image[] _rooms = new Image[0];
        [SerializeField] private TMP_Text _location, _time, _summaryText;
        [SerializeField] private GameObject _summary;
        [Tooltip("아직 가지 않은 방 아이콘에 곱하는 색(어둡게)")]
        [SerializeField] private Color _notVisited = new Color(0.4f, 0.4f, 0.4f, 1f);
        [Tooltip("보스가 약해져 정화할 수 있는 동안 지금 여정 원이 이 밝기까지 깜박인다")]
        [SerializeField] private Color _pulseDim = new Color(0.55f, 0.55f, 0.55f, 1f);

        /// <summary>방 진행 아이콘 5칸의 종류. 지금 1스테이지에는 이벤트 방이 없어서 4번 칸은 지나가지 않는다(어둡게 남는다).</summary>
        public static readonly HudSkin.RoomKind[] RoomKinds =
            { HudSkin.RoomKind.Start, HudSkin.RoomKind.Battle, HudSkin.RoomKind.Battle, HudSkin.RoomKind.Event, HudSkin.RoomKind.Boss };
        static readonly string[] RoomNames = { "시작", "전투", "전투", "이벤트", "보스" };

        private readonly bool[] _visited = new bool[5];
        private PlayerInputReader _input;
        private PlayerPartyController _party;
        private PlayerFarewellController _farewell;
        private HudSkin.JourneyMark _firstOutcome = HudSkin.JourneyMark.Empty;
        public float ElapsedSeconds { get; private set; }

        private void Awake()
        {
            _input = _player.GetComponent<PlayerInputReader>();
            _party = _player.GetComponent<PlayerPartyController>();
            _farewell = _player.GetComponent<PlayerFarewellController>();
        }

        private void OnEnable()
        {
            _bossRoom.OnBossKilled.AddListener(RecordKill);
            _bossRoom.OnBossPurified.AddListener(RecordPurification);
        }

        private void OnDisable()
        {
            _bossRoom.OnBossKilled.RemoveListener(RecordKill);
            _bossRoom.OnBossPurified.RemoveListener(RecordPurification);
            DebugGui.Covered = false;
        }

        private void RecordKill() => _firstOutcome = HudSkin.JourneyMark.Gem;
        private void RecordPurification() => _firstOutcome = HudSkin.JourneyMark.Seed;

        private void LateUpdate()
        {
            int room = _flow.CurrentRoomIndex;
            bool nextStage = room == 4;   // 1스테이지 완료 뒤 '다음 스테이지 입구'
            if (!nextStage && !_party.IsGameOver && (Time.timeScale > 0f || _farewell.IsSelecting || _flow.IsChoosingBuff))
                ElapsedSeconds += Time.unscaledDeltaTime;

            int mapIndex = room == 3 ? 4 : room;   // 보스 방은 이벤트 칸을 건너뛰어 5번째 칸
            if (!nextStage) _visited[mapIndex] = true;
            _location.text = nextStage ? "다음 스테이지 입구" : $"1·실험실·{RoomNames[mapIndex]}";
            ShowRooms(nextStage ? -1 : mapIndex);
            ShowJourney(nextStage);

            int seconds = Mathf.FloorToInt(ElapsedSeconds);
            string time = $"{seconds / 60:00}:{seconds % 60:00}";
            _time.transform.parent.gameObject.SetActive(GameSettings.ShowPlayTime);
            _time.text = time;

            bool show = _input.SummaryHeld && !_farewell.IsSelecting && !_flow.IsChoosingBuff;
            _summary.SetActive(show);
            DebugGui.Covered = show;   // 요약 창 위에 머리 위 글자·막대(IMGUI)가 겹쳐 그려지지 않게
            if (show)
                _summaryText.text = $"{_location.text}   ·   {time}\n시작 — 전투 1 — 전투 2 — 보스\n여정  실험실 · {OutcomeName()}\n\n{_partyHud.Summary()}";
        }

        // 지금 방은 노란 테 그림, 지나온 방은 보통 그림, 아직 가지 않은 방은 어둡게
        private void ShowRooms(int current)
        {
            for (int i = 0; i < _rooms.Length; i++)
            {
                _rooms[i].sprite = _skin.Room(RoomKinds[i], i == current);
                _rooms[i].color = _visited[i] ? Color.white : _notVisited;
            }
        }

        // 1스테이지 원은 보스 결과(정화 → 씨앗, 처치 → 보석), 지금 있는 스테이지는 노란 테 그림
        private void ShowJourney(bool nextStage)
        {
            var boss = _bossRoom.Boss;
            bool weak = !nextStage && boss != null && boss.Health.IsAlive && boss.IsWeakened;
            for (int i = 0; i < _journey.Length; i++)
            {
                bool current = i == (nextStage ? 1 : 0);
                _journey[i].sprite = _skin.Journey(i == 0 ? _firstOutcome : HudSkin.JourneyMark.Empty, current);
                _journey[i].color = Color.white;
            }
            // 보스가 약해져 정화할 수 있는 동안 지금 원이 깜박인다(정화하면 씨앗을 얻는다는 신호)
            if (weak && _journey.Length > 0)
                _journey[0].color = Color.Lerp(Color.white, _pulseDim, Mathf.PingPong(Time.time * 2f, 1f));
        }

        private string OutcomeName() => _firstOutcome switch
        {
            HudSkin.JourneyMark.Seed => "씨앗",
            HudSkin.JourneyMark.Gem => "결정",
            _ => "진행 중",
        };
    }
}
