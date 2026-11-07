using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    [DefaultExecutionOrder(220)]
    public sealed class StageHudCombat : MonoBehaviour
    {
        [SerializeField] private StageLabFlow _flow;
        [SerializeField] private GameObject _player;
        [SerializeField] private Camera _camera;
        [SerializeField] private GameObject _wavePanel, _bossPanel, _announcement, _pillarPanel, _purifyPanel;
        [SerializeField] private TMP_Text _waveText, _bossText, _announcementText;
        [SerializeField] private Image _bossFill, _purifyFill;
        [SerializeField] private RectTransform _weakThreshold;
        [SerializeField] private Image[] _pillarFills;
        [SerializeField] private TMP_Text[] _edgeLabels;
        [SerializeField, Min(0f)] private float _announcementSeconds = 1.5f;

        private readonly int[] _offscreen = new int[4];
        private PlayerPurification _purification;
        private StageLabRoom _lastRoom;
        private int _shownWave;
        private bool _shownClear;
        private float _announcementUntil;

        private void Awake() => _purification = _player.GetComponent<PlayerPurification>();

        private void LateUpdate()
        {
            StageLabRoom room = _flow.CurrentRoom;
            RoomWaves waves = room.Waves;
            if (_lastRoom != room)
            {
                _lastRoom = room;
                _shownWave = 0;
                _shownClear = waves != null && waves.IsCleared;
                _announcementUntil = 0f;
            }

            bool active = waves != null && waves.IsStarted && !waves.IsCleared;
            _wavePanel.SetActive(active);
            if (active)
            {
                float? next = waves.NextWaveWarningRemaining;
                string detail = next.HasValue ? $"  ·  다음 {Mathf.CeilToInt(next.Value)}초" : "";
                _waveText.text = $"웨이브 {waves.StartedWaves} / {waves.WaveCount}\n남은 적 {waves.RemainingEnemies}{detail}";
                if (_shownWave != waves.StartedWaves)
                {
                    _shownWave = waves.StartedWaves;
                    Announce($"웨이브 {_shownWave}");
                }
            }
            if (waves != null && waves.IsCleared && !_shownClear)
            {
                _shownClear = true;
                Announce("방 클리어");
            }
            _announcement.SetActive(Time.time < _announcementUntil);

            var boss = room.Boss != null ? room.Boss.Boss : null;
            ShowBoss(boss);
            ShowPurify(boss);
            ShowEdges(room, active);
        }

        private void Announce(string label)
        {
            _announcementText.text = label;
            _announcementUntil = Time.time + _announcementSeconds;
        }

        private void ShowBoss(BossBrain boss)
        {
            bool live = boss != null && boss.Health.IsAlive;
            _bossPanel.SetActive(live);
            if (!live) return;
            string state = boss.IsPermanentlyStunned ? " · 기절" : boss.IsEnraged ? " · 격앙" : boss.IsWeakened ? " · 약해짐" : "";
            _bossText.text = $"{boss.Data.DisplayName}{state}   {boss.Health.Hp}/{boss.Health.MaxHp}";
            _bossFill.fillAmount = boss.Health.Hp / (float)boss.Health.MaxHp;
            var anchor = new Vector2(boss.Data.WeakenRatio, 0.5f);
            _weakThreshold.anchorMin = _weakThreshold.anchorMax = anchor;
            bool pillars = boss.IsWeakened && boss.PillarCount > 0;
            _pillarPanel.SetActive(pillars);
            if (!pillars) return;
            for (int i = 0; i < _pillarFills.Length; i++)
                _pillarFills[i].fillAmount = i < boss.PillarCount ? boss.PillarProgress(i) : 0f;
        }

        private void ShowPurify(BossBrain boss)
        {
            var channel = boss != null ? boss.GetComponent<BossPurifyChannel>() : null;
            bool bossChannel = channel != null && channel.IsChanneling;
            bool active = bossChannel || _purification.IsChanneling;
            _purifyPanel.SetActive(active);
            if (active) _purifyFill.fillAmount = bossChannel ? channel.Progress : _purification.Progress;
        }

        private void ShowEdges(StageLabRoom room, bool active)
        {
            System.Array.Clear(_offscreen, 0, _offscreen.Length);
            if (active)
            {
                Vector2 center = room.Center;
                Vector2 half = room.SizeWithWalls * 0.5f;
                foreach (EnemyBrain enemy in EnemyBrain.All)
                {
                    if (enemy == null || !enemy.GetComponent<EnemyHealth>().IsAlive) continue;
                    Vector2 offset = enemy.Position - center;
                    if (Mathf.Abs(offset.x) > half.x || Mathf.Abs(offset.y) > half.y) continue;
                    Vector3 point = _camera.WorldToViewportPoint(enemy.Position);
                    float x = point.x - .5f;
                    float y = point.y - .5f;
                    if (Mathf.Abs(x) <= .5f && Mathf.Abs(y) <= .5f) continue;
                    int edge = Mathf.Abs(x) >= Mathf.Abs(y) ? (x < 0f ? 0 : 1) : (y > 0f ? 2 : 3);
                    _offscreen[edge]++;
                }
            }
            for (int i = 0; i < _edgeLabels.Length; i++)
            {
                TMP_Text label = _edgeLabels[i];
                label.gameObject.SetActive(_offscreen[i] > 0);
                if (_offscreen[i] > 0) label.text = $"{(i == 0 ? "◀" : i == 1 ? "▶" : i == 2 ? "▲" : "▼")} {_offscreen[i]}";
            }
        }
    }
}
