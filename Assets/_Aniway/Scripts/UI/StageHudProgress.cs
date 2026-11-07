using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    [DefaultExecutionOrder(220)]
    public sealed class StageHudProgress : MonoBehaviour
    {
        [SerializeField] private StageLabFlow _flow;
        [SerializeField] private BossRoom _bossRoom;
        [SerializeField] private GameObject _player;
        [SerializeField] private StageHudParty _partyHud;
        [SerializeField] private TMP_Text[] _journeyLabels;
        [SerializeField] private Image[] _journeyCells, _mapCells;
        [SerializeField] private TMP_Text _location, _time, _summaryText;
        [SerializeField] private GameObject _summary;

        private readonly bool[] _visited = new bool[5];
        private PlayerInputReader _input;
        private PlayerPartyController _party;
        private PlayerFarewellController _farewell;
        private string _firstOutcome = "";
        public float ElapsedSeconds { get; private set; }

        private void Awake()
        {
            _input = _player.GetComponent<PlayerInputReader>();
            _party = _player.GetComponent<PlayerPartyController>();
            _farewell = _player.GetComponent<PlayerFarewellController>();
            for (int i = 1; i < _journeyLabels.Length; i++) _journeyLabels[i].text = "";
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
        }

        private void RecordKill() => _firstOutcome = "결정";
        private void RecordPurification() => _firstOutcome = "씨앗";

        private void LateUpdate()
        {
            int room = _flow.CurrentRoomIndex;
            bool nextStage = room == 4;
            if (!nextStage && !_party.IsGameOver && (Time.timeScale > 0f || _farewell.IsSelecting || _flow.IsChoosingBuff))
                ElapsedSeconds += Time.unscaledDeltaTime;

            string location = room switch
            {
                0 => "시작", 1 => "전투 1", 2 => "전투 2", 3 => "보스", _ => "다음 스테이지 입구"
            };
            _location.text = nextStage ? location : $"1 · 실험실 · {location}";
            int mapIndex = room == 3 ? 4 : room;
            if (!nextStage) _visited[mapIndex] = true;
            for (int i = 0; i < _mapCells.Length; i++)
                _mapCells[i].color = !nextStage && i == mapIndex ? new Color(.25f, .62f, .69f)
                    : _visited[i] ? new Color(.29f, .39f, .44f) : new Color(.17f, .20f, .23f);

            var boss = _bossRoom.Boss;
            bool weak = boss != null && boss.Health.IsAlive && boss.IsWeakened;
            _journeyLabels[0].text = _firstOutcome.Length > 0 ? _firstOutcome : "1";
            _journeyCells[0].color = _firstOutcome == "씨앗" ? new Color(.26f, .53f, .35f)
                : _firstOutcome == "결정" ? new Color(.48f, .28f, .61f)
                : weak ? Color.Lerp(new Color(.25f, .42f, .52f), new Color(.50f, .74f, .82f), Mathf.PingPong(Time.time * 2f, 1f))
                : new Color(.25f, .42f, .52f);
            _journeyLabels[1].text = nextStage ? "2" : "";
            _journeyCells[1].color = nextStage ? new Color(.25f, .42f, .52f) : new Color(.17f, .20f, .23f);

            int seconds = Mathf.FloorToInt(ElapsedSeconds);
            string time = $"{seconds / 60:00}:{seconds % 60:00}";
            _time.transform.parent.gameObject.SetActive(GameSettings.ShowPlayTime);
            _time.text = time;

            bool show = _input.SummaryHeld && !_farewell.IsSelecting && !_flow.IsChoosingBuff;
            _summary.SetActive(show);
            if (show)
                _summaryText.text = $"{_location.text}   ·   {time}\n시작 — 전투 1 — 전투 2 — 보스\n여정  실험실 · {(_firstOutcome.Length > 0 ? _firstOutcome : "진행 중")}\n\n{_partyHud.Summary()}";
        }
    }
}
