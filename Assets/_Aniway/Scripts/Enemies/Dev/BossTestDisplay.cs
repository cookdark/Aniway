using UnityEngine;

namespace AniWay
{
    /// <summary>보스 시험 화면 표시: HP 막대(35% 표시)·기둥 3개 진행도·지금 상태·경직 게이지. 시험용이고 읽기만 한다.
    /// 상태가 바뀔 때와 알림이 올 때 Console에 시각과 함께 적어서 시간 규칙을 확인할 수 있게 한다. 진짜 UI는 UI 담당이 같은 값을 읽어서 만든다.</summary>
    public class BossTestDisplay : MonoBehaviour
    {
        static readonly string[] StateNames = { "등장", "이동", "예고", "공격", "회복", "경직", "전환", "기절", "쓰러짐" };

        [SerializeField] BossRoom _room;
        [SerializeField] int _fontSize = 22;

        BossBrain _watched;
        BossBrain.State _lastState;
        float _spawnedAt;

        void Awake()
        {
            if (_room == null) return;
            _room.OnBossStarted.AddListener(() => Note("보스전 시작"));
            _room.OnBossWeakened.AddListener(() => Note("약해짐"));
            _room.OnBossStunned.AddListener(() => Note("영구 기절"));
            _room.OnBossKilled.AddListener(() => Note("처치"));
            _room.OnBossPurified.AddListener(() => Note("정화 완료"));
            _room.OnMinionKilled.AddListener(() => Note("부하 처치"));
        }

        void Update()
        {
            BossBrain boss = _room != null ? _room.Boss : null;
            if (boss != _watched)
            {
                _watched = boss;
                _spawnedAt = Time.time;
                _lastState = BossBrain.State.Intro;
            }
            if (boss == null || boss.Current == _lastState) return;
            _lastState = boss.Current;
            string pattern = boss.CurrentPattern != null ? " · " + boss.CurrentPattern.PatternName : "";
            Debug.Log($"[보스] +{Time.time - _spawnedAt:0.0}초 · {StateNames[(int)_lastState]}{pattern} · HP {boss.Health.Hp}", boss);
        }

        void Note(string message) => Debug.Log($"[알림] +{Time.time - _spawnedAt:0.0}초 · {message}", this);

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || _room == null) return;
            float k = DebugGui.Scale;
            BossBrain boss = _room.Boss;
            string keys = "Z 소환 · X HP −10%(Shift +10%) · C 패턴 고정 · V 기둥 정화 · B 경직 게이지";
            DebugGui.Text(new Rect(20f * k, Screen.height - 90f * k, 1400f * k, 30f * k), keys, new Color(1f, 1f, 1f, 0.85f), 18, TextAnchor.LowerLeft);
            if (boss == null)
            {
                DebugGui.Text(new Rect(0f, 16f * k, Screen.width, 40f * k), "방에 들어가거나 Z를 누르면 보스가 나온다", Color.white, _fontSize, TextAnchor.UpperCenter);
                return;
            }
            DrawHpBar(boss, k);
            DrawLines(boss, k);
        }

        // 위쪽 가운데 HP 막대. 격앙 전에는 35% 지점에 흰 눈금을 표시한다
        void DrawHpBar(BossBrain boss, float k)
        {
            var bar = new Rect(Screen.width * 0.5f - 400f * k, 16f * k, 800f * k, 24f * k);
            DebugGui.Box(bar, new Color(0f, 0f, 0f, 0.7f));
            var fill = new Rect(bar.x, bar.y, bar.width * boss.Health.Hp / boss.Health.MaxHp, bar.height);
            DebugGui.Box(fill, boss.IsWeakened ? new Color(0.4f, 0.95f, 1f) : new Color(0.9f, 0.3f, 0.3f));
            if (!boss.IsEnraged)
                DebugGui.Box(new Rect(bar.x + bar.width * boss.Data.WeakenRatio - 1.5f * k, bar.y - 4f * k, 3f * k, bar.height + 8f * k), Color.white);
        }

        void DrawLines(BossBrain boss, float k)
        {
            string pattern = boss.CurrentPattern != null ? " · " + boss.CurrentPattern.PatternName : "";
            string forced = boss.Chooser.Forced != null ? $" · 고정: {boss.Chooser.Forced.PatternName}" : "";
            string rage = boss.IsEnraged ? " · 격앙" : "";
            string line = $"{boss.Data.DisplayName} HP {boss.Health.Hp}/{boss.Health.MaxHp} · {StateNames[(int)boss.Current]}{pattern}{rage}{forced} · 경직 잔량 {Mathf.Max(0f, boss.Status.GaugeNeed - boss.Status.Gauge):0.#}/{boss.Status.GaugeNeed:0.#}";
            DebugGui.Text(new Rect(0f, 46f * k, Screen.width, 34f * k), line, Color.white, _fontSize, TextAnchor.UpperCenter);

            if (boss.PillarCount == 0) return;
            string pillars = "기둥";
            for (int i = 0; i < boss.PillarCount; i++) pillars += $"  {i + 1}: {boss.PillarProgress(i) * 100f:0}%";
            DebugGui.Text(new Rect(0f, 78f * k, Screen.width, 34f * k), pillars, new Color(0.8f, 0.6f, 1f), _fontSize, TextAnchor.UpperCenter);

            // 기절한 본체를 정화하는 동안의 진행도
            var channel = boss.GetComponent<BossPurifyChannel>();
            if (channel == null || !boss.IsPermanentlyStunned || !channel.IsChanneling) return;
            DebugGui.Text(new Rect(0f, 110f * k, Screen.width, 34f * k), $"본체 정화 {channel.Progress * 100f:0}%", new Color(0.4f, 0.95f, 1f), _fontSize, TextAnchor.UpperCenter);
        }
    }
}
