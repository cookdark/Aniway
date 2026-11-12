using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>HUD 가운데의 전투 정보: 위쪽 웨이브 판 · 보스 막대(이름·상태, 35% 선) · 오염 기둥 3개, 화면 가운데 방 이름 띠,
    /// 정화 게이지, 화면 밖 적 화살표(네 방향, 그쪽 적 수).
    /// 띠는 줄 세우기(큐): 방에 들어가면 방 이름 → 웨이브가 시작되면 '웨이브 n' → 다 깨면 '방 클리어'를 차례로 1.5초씩 보인다.
    /// 자동 교대(동물이 쓰러져 바뀜)만은 줄을 서지 않고 떠 있는 띠를 끊고 바로 이유를 보인다 — 교대 순간에 '왜'가 보여야 해서다.
    /// 띠가 떠 있는 동안은 띠 자리를 DebugGui에 알린다 → 띠와 겹치는 적 머리 위 표시(IMGUI — 캔버스보다 위에 그려진다)는 그리지 않는다.</summary>
    [DefaultExecutionOrder(220)]
    public sealed class StageHudCombat : MonoBehaviour
    {
        [SerializeField] private StageLabFlow _flow;
        [SerializeField] private GameObject _player;
        [SerializeField] private Camera _camera;
        [SerializeField] private HudSkin _skin;
        [Header("웨이브")]
        [SerializeField] private GameObject _wavePanel;
        [SerializeField] private TMP_Text _waveTitle, _waveDetail;
        [Header("보스")]
        [SerializeField] private GameObject _bossPanel, _pillarPanel;
        [SerializeField] private TMP_Text _bossName;
        [SerializeField] private Image _bossFill;
        [Tooltip("35% 선. 보스 막대(Fill)의 자식이라 앵커 x를 약해짐 비율로 두면 그 자리에 선다")]
        [SerializeField] private RectTransform _weakMarker;
        [SerializeField] private Image[] _pillars = new Image[0];
        [Header("방 이름 띠")]
        [SerializeField] private GameObject _banner;
        [SerializeField] private TMP_Text _bannerText;
        [SerializeField, Min(0f)] private float _bannerSeconds = 1.5f;
        [Tooltip("자동 교대 띠. {0} = 쓰러진 동물, {1} = 들어온 동물")]
        [SerializeField] private string _autoSwapText = "{0} 전투 불능 → {1}";
        [Header("정화 게이지")]
        [SerializeField] private GameObject _purifyPanel;
        [SerializeField] private Image _purifyFill;
        [Header("화면 밖 적: 왼쪽·오른쪽·위·아래")]
        [SerializeField] private GameObject[] _edgeMarks = new GameObject[0];
        [SerializeField] private TMP_Text[] _edgeCounts = new TMP_Text[0];

        private readonly int[] _offscreen = new int[4];
        private readonly Queue<string> _bannerQueue = new Queue<string>();
        private readonly Vector3[] _bannerCorners = new Vector3[4];
        private Canvas _canvas;
        private PlayerPurification _purification;
        private PlayerPartyController _party;
        private StageLabRoom _lastRoom;
        private int _shownWave;
        private bool _shownClear;
        private float _bannerUntil;

        private void Awake()
        {
            _purification = _player.GetComponent<PlayerPurification>();
            _party = _player.GetComponent<PlayerPartyController>();
            _canvas = _banner.GetComponentInParent<Canvas>().rootCanvas;
        }

        private void OnEnable() => _party.Swapped += OnSwapped;

        private void OnDisable()
        {
            _party.Swapped -= OnSwapped;
            DebugGui.CoveredArea = Rect.zero;
        }

        // 자동 교대만: 떠 있는 띠를 끊고 바로 보인다(줄 서 있던 띠는 그 뒤에 차례로)
        private void OnSwapped(int previous, int index, bool automatic)
        {
            if (!automatic) return;
            _bannerText.text = string.Format(_autoSwapText, AnimalName(previous), AnimalName(index));
            _bannerUntil = Time.time + _bannerSeconds;
            _banner.SetActive(true);
        }

        private string AnimalName(int index)
        {
            PlayerAnimalState state = _party.GetState(index);
            return state != null ? state.Data.DisplayName : "";
        }

        private void LateUpdate()
        {
            StageLabRoom room = _flow.CurrentRoom;
            RoomWaves waves = room.Waves;
            if (_lastRoom != room)
            {
                // 새 방: 앞 방의 띠는 지우고 방 이름부터 보인다
                _lastRoom = room;
                _shownWave = 0;
                _shownClear = waves != null && waves.IsCleared;
                _bannerQueue.Clear();
                _bannerUntil = 0f;
                Announce(room.DisplayName);
            }

            bool active = waves != null && waves.IsStarted && !waves.IsCleared;
            _wavePanel.SetActive(active);
            if (active) ShowWave(waves);
            if (waves != null && waves.IsCleared && !_shownClear)
            {
                _shownClear = true;
                Announce("방 클리어");
            }
            ShowBanner();

            var boss = room.Boss != null ? room.Boss.Boss : null;
            ShowBoss(boss);
            ShowPurify(boss);
            ShowEdges(room, active);
        }

        private void ShowWave(RoomWaves waves)
        {
            _waveTitle.text = $"웨이브 {waves.StartedWaves}/{waves.WaveCount}";
            float? next = waves.NextWaveWarningRemaining;
            _waveDetail.text = $"남은 적 {waves.RemainingEnemies}" + (next.HasValue ? $" · 다음 웨이브 {Mathf.CeilToInt(next.Value)}초" : "");
            if (_shownWave == waves.StartedWaves) return;
            _shownWave = waves.StartedWaves;
            Announce($"웨이브 {_shownWave}");
        }

        private void Announce(string label)
        {
            if (!string.IsNullOrEmpty(label)) _bannerQueue.Enqueue(label);
        }

        // 지금 띠가 끝났고 기다리는 글이 있으면 다음 글을 보인다
        private void ShowBanner()
        {
            if (Time.time >= _bannerUntil && _bannerQueue.Count > 0)
            {
                _bannerText.text = _bannerQueue.Dequeue();
                _bannerUntil = Time.time + _bannerSeconds;
            }
            _banner.SetActive(Time.time < _bannerUntil);
            ShareBannerArea();
        }

        // 띠의 화면 자리를 IMGUI 좌표(왼쪽 위 0, 아래로 y 증가)로 바꿔 DebugGui에 알린다. 띠가 없으면 Rect.zero
        private void ShareBannerArea()
        {
            if (!_banner.activeSelf)
            {
                DebugGui.CoveredArea = Rect.zero;
                return;
            }
            ((RectTransform)_banner.transform).GetWorldCorners(_bannerCorners);   // 왼쪽 아래 · 왼쪽 위 · 오른쪽 위 · 오른쪽 아래
            Camera cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, _bannerCorners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, _bannerCorners[2]);
            DebugGui.CoveredArea = Rect.MinMaxRect(min.x, Screen.height - max.y, max.x, Screen.height - min.y);
        }

        private void ShowBoss(BossBrain boss)
        {
            bool live = boss != null && boss.Health.IsAlive;
            _bossPanel.SetActive(live);
            if (!live) return;
            string state = boss.IsPermanentlyStunned ? " · 기절" : boss.IsEnraged ? " · 격앙" : boss.IsWeakened ? " · 약해짐" : "";
            _bossName.text = boss.Data.DisplayName + state;
            _bossFill.fillAmount = boss.Health.Hp / (float)boss.Health.MaxHp;
            _weakMarker.anchorMin = _weakMarker.anchorMax = new Vector2(boss.Data.WeakenRatio, 0.5f);
            bool pillars = boss.IsWeakened && boss.PillarCount > 0;
            _pillarPanel.SetActive(pillars);
            if (!pillars) return;
            for (int i = 0; i < _pillars.Length; i++)
                _pillars[i].sprite = _skin.Pillar(i < boss.PillarCount ? boss.PillarProgress(i) : 0f);
        }

        private void ShowPurify(BossBrain boss)
        {
            var channel = boss != null ? boss.GetComponent<BossPurifyChannel>() : null;
            bool bossChannel = channel != null && channel.IsChanneling;
            bool active = bossChannel || _purification.IsChanneling;
            _purifyPanel.SetActive(active);
            if (active) _purifyFill.fillAmount = bossChannel ? channel.Progress : _purification.Progress;
        }

        // 방 안에 있지만 화면 밖에 있는 적을 네 방향으로 센다(왼쪽·오른쪽·위·아래 중 더 많이 벗어난 쪽)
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
            for (int i = 0; i < _edgeMarks.Length; i++)
            {
                _edgeMarks[i].SetActive(_offscreen[i] > 0);
                if (_offscreen[i] > 0) _edgeCounts[i].text = _offscreen[i].ToString();
            }
        }
    }
}
