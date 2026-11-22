using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    // 전갈의 공격 선택과 별도로, 방 전체에서 파도 하나만 진행합니다.
    [RequireComponent(typeof(BossBrain))]
    public sealed class ScorpionSandWave : MonoBehaviour
    {
        [SerializeField] ScorpionSandWaveData _settings;

        enum Phase { Dormant, Waiting, Warning, Crossing }
        Phase _phase;
        BossBrain _boss;
        PlayerPartyController _party;
        ScorpionSandWaveView _view;
        System.Random _random;
        readonly List<IDamageable> _contacts = new();
        readonly HashSet<IDamageable> _touched = new();
        readonly List<Vector2> _open = new();
        Rect _floor;
        Vector2 _origin, _direction;
        float _length, _span, _distance, _until;
        bool _avoidLast = true;

        void Awake() => _boss = GetComponent<BossBrain>();

        void OnEnable()
        {
            _boss.WeakenStarted += Clear;
            _boss.Weakened += RestartAfterPillars;
            _boss.PermanentlyStunned += Clear;
            _boss.Killed += Clear;
            _boss.Purified += Clear;
        }

        void Start()
        {
            if (_boss.Room == null || _settings == null || _settings.GrainSprite == null ||
                (_settings.FrontArt == null && _settings.RidgeSprite == null)) { enabled = false; return; }
            var room = _boss.Room.GetComponentInParent<StageLabRoom>();
            if (room != null)
            {
                Vector2 min = room.transform.position;
                _floor = new Rect(min, (room.Center - min) * 2f);
            }
            else
            {
                Bounds b = _boss.Room.GetComponent<BoxCollider2D>().bounds;
                _floor = new Rect(b.min, b.size);
            }
            _length = Mathf.Min(_floor.width, _floor.height) * _settings.LengthFraction;
            _random = new System.Random(_boss.Settings.Seed + 137);
            _view = ScorpionSandWaveView.Create(_boss.Room.transform, _settings.GrainSprite, _settings.RidgeSprite, _settings.FrontArt);
        }

        void OnDisable()
        {
            _boss.WeakenStarted -= Clear;
            _boss.Weakened -= RestartAfterPillars;
            _boss.PermanentlyStunned -= Clear;
            _boss.Killed -= Clear;
            _boss.Purified -= Clear;
            Clear();
        }

        void OnDestroy()
        {
            if (_view != null) Destroy(_view.gameObject);
        }

        void Update()
        {
            if (_view == null) return;
            if (_party == null && _boss.Target != null) _party = _boss.Target.GetComponent<PlayerPartyController>();
            if (!_boss.isActiveAndEnabled || _boss.Room == null || !_boss.Room.isActiveAndEnabled ||
                _boss.Current == BossBrain.State.Dead || _boss.IsPermanentlyStunned || (_party != null && _party.IsGameOver))
            {
                enabled = false;
                return;
            }
            if (_boss.Current == BossBrain.State.Intro || _boss.Current == BossBrain.State.Transition || Time.deltaTime <= 0f) return;
            switch (_phase)
            {
                case Phase.Dormant:
                    Wait(_settings.FirstDelay);
                    break;
                case Phase.Waiting:
                    if (Time.time >= _until) BeginWarning();
                    break;
                case Phase.Warning:
                    _view.Draw(0f, _settings.WarningSeconds - (_until - Time.time), true);
                    if (Time.time >= _until) _phase = Phase.Crossing;
                    break;
                case Phase.Crossing:
                    Cross();
                    break;
            }
        }

        void BeginWarning()
        {
            _open.Clear();
            if (_boss.IsEnraged)
                for (int i = 0; i < _boss.PillarCount; i++)
                    if (_boss.PillarProgress(i) < 1f) _open.Add(_boss.Room.PillarSpots[i]);

            // 높이가 비슷한 기둥 둘만 남아 가로로 나눌 수 없으면 세로 경로를 고릅니다.
            bool horizontal = true;
            if (!TryLane(horizontal, out float lane))
            {
                horizontal = false;
                if (!TryLane(horizontal, out lane)) { Wait(NextGap()); return; }
            }
            if (_open.Count == 1) _avoidLast = !_avoidLast;
            bool forward = _random.Next(2) == 0;
            _direction = horizontal ? Vector2.right : Vector2.up;
            if (!forward) _direction = -_direction;
            _origin = horizontal ? new Vector2(forward ? _floor.xMin : _floor.xMax, lane)
                : new Vector2(lane, forward ? _floor.yMin : _floor.yMax);
            _span = horizontal ? _floor.width : _floor.height;
            _distance = 0f;
            _touched.Clear();
            _view.Begin(_origin, _direction, _span, _length, _settings.Thickness);
            _until = Time.time + _settings.WarningSeconds;
            _phase = Phase.Warning;
        }

        bool TryLane(bool horizontal, out float lane)
        {
            float margin = _length * 0.5f + _settings.EndClearance;
            float min = (horizontal ? _floor.yMin : _floor.xMin) + margin;
            float max = (horizontal ? _floor.yMax : _floor.xMax) - margin;
            int valid = 0;
            lane = 0f;
            if (max < min) return false;
            int steps = Mathf.Max(1, Mathf.CeilToInt((max - min) * 4f));
            for (int i = 0; i <= steps; i++)
            {
                float center = Mathf.Lerp(min, max, i / (float)steps);
                int threatened = 0, safe = 0;
                foreach (Vector2 spot in _open)
                {
                    float outside = Mathf.Abs((horizontal ? spot.y : spot.x) - center) - _length * 0.5f;
                    if (outside <= -0.4f) threatened++;
                    if (outside >= _settings.SafeApproach) safe++;
                }
                if (_open.Count > 1 && (threatened == 0 || safe == 0)) continue;
                if (_open.Count == 1 && (_avoidLast ? safe == 0 : threatened == 0)) continue;
                // 유효한 후보마다 같은 확률을 줍니다. 정화 입력과 플레이어 위치는 쓰지 않습니다.
                if (_random.Next(++valid) == 0) lane = center;
            }
            return valid > 0;
        }

        void Cross()
        {
            float next = Mathf.Min(_span, _distance + Time.deltaTime * _settings.Speed);
            Vector2 rear = _origin + _direction * (_distance - _settings.Thickness * 0.5f);
            HitScan.Box(rear, _direction, next - _distance + _settings.Thickness, _length, _boss.TargetLayers, _contacts);
            foreach (IDamageable target in _contacts)
            {
                if (!_touched.Add(target)) continue;
                target.TakeDamage(new DamageInfo { Amount = _settings.Damage, AttackName = "모래 파도",
                    Element = _boss.Data.Element, Source = _boss.gameObject });
            }
            _distance = next;
            _view.Draw(_distance, _distance / _settings.Speed, false);
            if (_distance >= _span) Wait(NextGap());
        }

        float NextGap()
        {
            Vector2 gap = _boss.IsEnraged ? _settings.EnragedGap : _settings.NormalGap;
            return Mathf.Max(0f, Mathf.Lerp(gap.x, gap.y, (float)_random.NextDouble()));
        }

        void RestartAfterPillars()
        {
            _avoidLast = true;
            if (_view != null) Wait(NextGap());
        }

        void Clear()
        {
            _phase = Phase.Dormant;
            if (_view != null) _view.gameObject.SetActive(false);
        }

        void Wait(float delay)
        {
            Clear();
            _phase = Phase.Waiting;
            _until = Time.time + delay;
        }
    }
}
