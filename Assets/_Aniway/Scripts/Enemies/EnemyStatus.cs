using UnityEngine;

namespace AniWay
{
    /// <summary>적이 상태 효과를 받는 곳(팀 기준 5.4 IStatusReceiver · 명세서 SFR-008). 거는 쪽(스킬·습성·교대 공격)은 ApplyStatus만 부른다.
    /// 면역·중첩·시간 갱신·약한 효과·보스 경직 게이지 전환을 모두 여기서 정한다. 수치는 StatusRules 에셋 한곳에 있다.
    /// 지속 피해(화상·중독)와 넉백 벽 충돌 피해는 HP에서 직접 빼므로 껍질로 줄지 않는다. 넉백은 하던 공격을 끊지 않는다(끊는 것은 마비와 약해지는 순간의 비틀거림, 보스는 경직).</summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyStatus : MonoBehaviour, IStatusReceiver
    {
        static readonly string[] Names = { "화상", "젖음", "속박", "넉백", "마비", "중독" };   // StatusEffect 순서

        [SerializeField] StatusRules _rules;
        [Tooltip("상태 색을 섞어 보여 줄 몸 그림")]
        [SerializeField] SpriteRenderer _body;

        /// <summary>시험 씬에서만 켠다(EnemyTestSpawner): 걸림·면역·지속 피해·경직 게이지를 Console에 적는다.</summary>
        public static bool LogToConsole;

        IEnemyBody _brain;
        EnemyHealth _health;
        Rigidbody2D _rb;
        Color _baseColor;

        // 효과마다 끝나는 시각. 속박은 '풀린 지 얼마나 됐나'를 보므로 아주 옛날 시각으로 시작한다
        float _burnUntil, _wetUntil, _paralyzeUntil, _poisonUntil, _paralyzeImmuneUntil;
        bool _electricParalysis;
        StatusFxLoop _burnVisual, _wetVisual, _stunVisual, _electricVisual;
        PoisonStatusVisual _poisonVisual;
        float _rootUntil = -1000f;
        int _poisonStacks;
        GameObject _burnSource, _poisonSource;
        float _burnCarry, _poisonCarry, _nextDot;      // 지속 피해를 소수점까지 모아 두는 칸과 다음에 줄 시각
        double _gauge;                                 // 0.1씩 누적할 때 오차가 커지지 않게 보관합니다.
        float _gaugeNeed;
        readonly float[] _appliedAt = new float[6];     // 효과마다 마지막으로 걸린 시각(몸 색은 가장 최근 것)

        /// <summary>상성 순간(잡몹만, 몸 가운데 자리): 예고 중인 공격이 마비로 끊김 / 속박이 걸림(돌진·도약을 못 고른다). 연출만 듣는다.</summary>
        internal static event System.Action<Vector2> AnyAttackCancelled, AnyRooted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            LogToConsole = false;
            AnyAttackCancelled = AnyRooted = null;
        }

        Vector2 BodyCenter => _body != null ? (Vector2)_body.bounds.center : (Vector2)transform.position;

        /// <summary>켜져 있으면 경직 게이지가 차지 않는다(보스의 등장·전환·영구 기절).</summary>
        public bool GaugeLocked { get; set; }
        /// <summary>보스 경직 게이지와 다음 경직에 필요한 양(표시용).</summary>
        public float Gauge => (float)_gauge;
        public float GaugeNeed => _gaugeNeed;

        /// <summary>속박 중이면 걷지 못한다(공격은 된다).</summary>
        public bool IsRooted => Time.time < _rootUntil;
        public bool IsControlled => IsRooted || Time.time < _paralyzeUntil;
        /// <summary>걷는 속도에 곱하는 값(젖음이면 0.3). 돌진 속도에는 곱하지 않는다(초기값).</summary>
        public float MoveSpeedMultiplier => Time.time < _wetUntil ? _rules.WetMoveMultiplier : 1f;

        void Awake()
        {
            _brain = GetComponent<IEnemyBody>();
            _health = GetComponent<EnemyHealth>();
            _rb = GetComponent<Rigidbody2D>();
            if (_body != null) _baseColor = _body.color;
            if (_rules == null)
            {
                Debug.LogError($"{name}: EnemyStatus의 Rules(상태 효과 규칙)를 인스펙터에서 연결해야 한다", this);
                enabled = false;
                return;
            }
            _gaugeNeed = _rules.GaugeToStagger;
            for (int i = 0; i < _appliedAt.Length; i++) _appliedAt[i] = -1f;
        }

        public bool ApplyStatus(StatusRequest request)
        {
            if (!enabled || !_health.IsAlive) return false;
            if (_brain.Data.IsBoss && IsOwnElement(request.Effect)) return Report(request, "면역(자기 속성)", false);
            float now = Time.time;
            float weak = request.Weak ? _rules.WeakMultiplier : 1f;
            switch (request.Effect)
            {
                case StatusEffect.Burn:
                    float burn = Seconds(request, _rules.BurnSeconds);
                    _burnSource = request.Source;
                    _burnUntil = Mathf.Max(_burnUntil, now + burn);                    // 중첩 없이 시간 갱신(줄이지는 않는다)
                    return Applied(request, $"{burn:0.##}초");
                case StatusEffect.Wet:
                    float wet = Seconds(request, _rules.WetSeconds);
                    _wetUntil = Mathf.Max(_wetUntil, now + wet);
                    return Applied(request, $"{wet:0.##}초 · 걷기 ×{_rules.WetMoveMultiplier}");
                case StatusEffect.Root:
                    if (_brain.Data.IsBoss) return AddGauge(request, Mathf.Max(0f, request.BossGaugeOverride ?? (_rules.RootGauge * weak)));
                    AnyRooted?.Invoke(BodyCenter);
                    return Root(request, now);
                case StatusEffect.Knockback:
                    if (_brain.Data.IsBoss) return AddGauge(request, Mathf.Max(0f, request.BossGaugeOverride ?? (_rules.KnockbackGauge * weak)));
                    if (_brain.IsSuperArmor) return Report(request, "안 밀림(돌진·도약 중 — D14)", false);
                    return Push(request, _rules.KnockbackDistance * weak);
                case StatusEffect.Paralyze:
                    if (_brain.Data.IsBoss) return AddGauge(request, Mathf.Max(0f, request.BossGaugeOverride ?? (_rules.ParalyzeGauge * weak)));
                    if (now < _paralyzeImmuneUntil) return Report(request, $"면역(풀린 뒤 {_rules.ParalyzeImmunitySeconds:0.#}초)", false);
                    // 교대 공격도 일반 마비와 같은 시간을 쓰고, 보스 경직 점수에는 약한 효과를 적용합니다.
                    float para = request.DurationOverride > 0f ? request.DurationOverride : _rules.ParalyzeSeconds;
                    _electricParalysis = request.ElectricParalysisVisual;
                    if (!_electricParalysis && _brain is ICombatState combat && combat.IsTelegraphing)
                        AnyAttackCancelled?.Invoke(BodyCenter);
                    _brain.Stun(para, EnemyBrain.StunReason.Paralyze);                    // 마비는 하던 예고·공격을 끊는다
                    _paralyzeUntil = now + para;
                    _paralyzeImmuneUntil = _paralyzeUntil + _rules.ParalyzeImmunitySeconds;
                    return Applied(request, $"{para:0.##}초");
                case StatusEffect.Poison:
                    if (now >= _poisonUntil) _poisonStacks = 0;
                    _poisonSource = request.Source;
                    int add = request.Weak ? _rules.WeakPoisonStacks : Mathf.Max(1, request.PoisonStacks);
                    _poisonStacks = Mathf.Min(_rules.PoisonMaxStacks, _poisonStacks + add);
                    _poisonUntil = Mathf.Max(_poisonUntil, now + Seconds(request, _rules.PoisonSeconds));   // 쌓일 때 시간 갱신
                    if (_poisonStacks >= 5 && _health.IsGuarding && _brain.Data == AchievementProgress.Catalog?.TurtleEnemy)
                        AchievementRun.Record(request.Source, AchievementId.Venom);
                    return Applied(request, $"{_poisonStacks}중첩");
            }
            return false;
        }

        internal void ApplyBasicAttackStagger()
        {
            if (isActiveAndEnabled && !GaugeLocked && _rules.BasicAttackGauge > 0f)
                AccumulateGauge(_rules.BasicAttackGauge);
        }

        // 당김 스킬은 자기 점수를 사용합니다. 일반 넉백의 점수와 보스의 속성 면역은 유지합니다.
        public bool ApplyPullStagger(float amount, GameObject source)
        {
            if (!enabled || !_health.IsAlive || !_brain.Data.IsBoss) return false;
            var request = new StatusRequest { Effect = StatusEffect.Knockback, Source = source };
            if (IsOwnElement(request.Effect)) return Report(request, "면역(자기 속성)", false);
            float gauge = amount < 0f ? _rules.KnockbackGauge : amount;
            return gauge > 0f && AddGauge(request, gauge);
        }

        // 지속 피해: 초당 피해를 프레임마다 소수점까지 모아 두었다가, 0.5초마다(효과가 끝날 때도) 정수 부분만 HP에서 뺀다
        void Update()
        {
            if (!_health.IsAlive) return;
            float now = Time.time;
            if (_gauge > 0f && _rules.GaugeDecayPerSecond > 0f) _gauge = System.Math.Max(0d, _gauge - _rules.GaugeDecayPerSecond * Time.deltaTime);
            bool burning = now < _burnUntil, poisoned = now < _poisonUntil;
            if (burning) _burnCarry += _rules.BaseDamage * _rules.BurnDamageRatio * Time.deltaTime
                * PlayerSatiety.DamageMultiplierFrom(_burnSource);
            if (poisoned) _poisonCarry += _rules.BaseDamage * _rules.PoisonDamageRatio * _poisonStacks * Time.deltaTime
                * PlayerSatiety.DamageMultiplierFrom(_poisonSource);
            else _poisonStacks = 0;

            bool due = now >= _nextDot;
            if (due || (!burning && _burnCarry > 0f)) DealDot(ref _burnCarry, false, StatusEffect.Burn, burning);
            if (due || (!poisoned && _poisonCarry > 0f)) DealDot(ref _poisonCarry, true, StatusEffect.Poison, poisoned);
            if (due) _nextDot = now + _rules.DotInterval;
            UpdateTint(now);
        }

        void LateUpdate()
        {
            UpdateStatusVisuals();
            int stacks = _health.IsAlive && IsPoisoned ? _poisonStacks : 0;
            if (stacks > 0)
            {
                _poisonVisual ??= new PoisonStatusVisual(transform, _body);
                _poisonVisual.Show(stacks);
            }
            else _poisonVisual?.Hide();
        }

        void OnDisable()
        {
            StopStatusVisuals();
            _poisonVisual?.Hide();
        }

        void UpdateStatusVisuals()
        {
            if (!_health.IsAlive)
            {
                StopStatusVisuals();
                return;
            }
            float now = Time.time;
            bool burning = now < _burnUntil, wet = now < _wetUntil;
            BossBrain boss = _brain as BossBrain;
            // 패턴 종료까지 밀린 경직도 실제 경직 상태에 들어간 뒤부터 표시합니다.
            bool controlled = now < _paralyzeUntil || (boss != null && boss.Current == BossBrain.State.Stagger);
            bool electric = controlled && _electricParalysis;
            if (!burning && !wet && !controlled && !_burnVisual.IsVisible && !_wetVisual.IsVisible &&
                !_stunVisual.IsVisible && !_electricVisual.IsVisible)
                return;
            Vector2 foot = transform.position;
            Bounds body = _body != null ? _body.bounds : new Bounds(foot + Vector2.up * 0.35f, new Vector3(0.7f, 0.7f, 0f));
            float size = Mathf.Clamp(body.size.x, 0.75f, 1.5f);
            Vector2 lowBody = new Vector2(body.center.x, Mathf.Lerp(body.min.y, body.max.y, 0.38f));
            _burnVisual.Refresh(StatusFxKind.Burn, burning, transform, lowBody, size, 0.82f);
            _wetVisual.Refresh(StatusFxKind.Wet, wet, transform, foot + Vector2.up * 0.04f, size, 0.78f);
            float stunSize = Mathf.Clamp(body.size.x, 0.95f, 1.15f);
            Vector2 head = new Vector2(body.center.x, body.max.y + 0.54f);
            if (boss != null)
            {
                // 악어와 전갈이 옆을 볼 때 꼬리 쪽이 아니라 머리 쪽에 표시합니다.
                head.x += boss.RenderedFacing.x * body.size.x * 0.20f;
                head.y = body.max.y + 0.44f;
                stunSize = Mathf.Clamp(body.size.x * 0.65f, 1.25f, 1.60f);
            }
            if (electric)
            {
                _stunVisual.Stop(transform);
                Vector2 electricHead = PlatypusFx.ElectricHead(body);
                electricHead.x = head.x;
                _electricVisual.Refresh(StatusFxKind.ElectricParalysis, true, transform, electricHead, stunSize, 1f);
            }
            else
            {
                _electricVisual.Stop(transform);
                _stunVisual.Refresh(StatusFxKind.Stun, controlled, transform, head, stunSize, 1f, 0.08f);
            }
        }

        void StopStatusVisuals()
        {
            _burnVisual.Stop(transform);
            _wetVisual.Stop(transform);
            _stunVisual.Stop(transform);
            _electricVisual.Stop(transform);
        }

        // 모아 둔 피해의 정수 부분만 뺀다(소수점은 다음에, 효과가 끝났으면 버린다). 중독은 HP를 1 아래로 내리지 않는다
        void DealDot(ref float carry, bool keepOne, StatusEffect effect, bool stillActive)
        {
            int amount = Mathf.FloorToInt(carry + 0.001f);
            carry = stillActive ? Mathf.Max(0f, carry - amount) : 0f;
            if (amount <= 0) return;
            int lost = _health.LoseHp(amount, keepOne, effect);
            if (lost > 0) Log($"{Names[(int)effect]} 피해 {lost} · HP {_health.Hp}/{_health.MaxHp}");
        }

        // 속박: 걷지 못한다(공격은 된다). 풀린 뒤 정한 시간 안에 다시 걸리면 지속 절반.
        // 돌진·도약 도중이면 그 동작은 끝까지 하고(EnemyBrain), 남은 속박 시간만큼 그 뒤에 못 걷는다
        bool Root(StatusRequest request, float now)
        {
            float seconds = Seconds(request, _rules.RootSeconds);
            bool again = now >= _rootUntil && now - _rootUntil <= _rules.RootRepeatWindow;
            if (again) seconds *= _rules.RootRepeatMultiplier;
            _rootUntil = Mathf.Max(_rootUntil, now + seconds);
            return Applied(request, $"{seconds:0.##}초" + (again ? $"(풀린 뒤 {_rules.RootRepeatWindow:0.#}초 안이라 절반)" : ""));
        }

        // 넉백: 바로 민다. 몸 크기의 원을 미는 방향으로 쓸어 봐서(CircleCast) 벽에 걸리면 그 자리에서 멈추고 추가 피해.
        // 하던 공격은 끊지 않는다 — 몸에 붙은 예고는 몸을 따라가고, 바닥 지점 예고는 그 자리에 남는다
        bool Push(StatusRequest request, float distance)
        {
            Vector2 dir = request.Direction;
            if (dir.sqrMagnitude < 0.0001f) return Report(request, "방향이 없어 안 밀림", false);
            dir.Normalize();
            float radius = _brain.Data.BodyRadius * 0.9f;   // 살짝 작게: 벽에 붙어 있어도 처음부터 걸리지 않게
            RaycastHit2D wall = Physics2D.CircleCast(_rb.position, radius, dir, distance, _brain.WallLayers);
            RaycastHit2D swamp = Physics2D.CircleCast(_rb.position, _brain.Data.BodyRadius, dir, distance, SwampTerrain.Mask);
            if (swamp.collider != null && (wall.collider == null || swamp.distance < wall.distance))
            {
                _rb.position += dir * swamp.distance;
                return Applied(request, $"늪 가장자리까지 {swamp.distance:0.#}m");
            }
            _rb.position += dir * (wall.collider != null ? wall.distance : distance);
            if (wall.collider == null) return Applied(request, $"{distance:0.#}m");
            int damage = Mathf.RoundToInt(_rules.BaseDamage * _rules.KnockbackWallDamageRatio
                * PlayerSatiety.DamageMultiplierFrom(request.Source));
            int lost = _health.LoseHp(damage, false, StatusEffect.Knockback);
            return Applied(request, $"벽에 부딪힘 — 추가 피해 {lost} · HP {_health.Hp}/{_health.MaxHp}");
        }

        // 보스: 속박·마비·넉백 대신 경직 게이지를 채운다. 다 차면 경직하고, 다음에 필요한 양은 GaugeGrowth배(SFR-008)
        bool AddGauge(StatusRequest request, float amount)
        {
            if (GaugeLocked) return Report(request, "게이지 잠김", false);
            float need = _gaugeNeed;
            if (!AccumulateGauge(amount, request.ElectricParalysisVisual))
                return Report(request, $"경직 누적 {_gauge:0.#}/{_gaugeNeed:0.#}", true);
            return Report(request, $"경직 게이지 {need:0} 다 참 → {_rules.StaggerSeconds:0.#}초 경직(다음엔 {_gaugeNeed:0})", true);
        }

        bool AccumulateGauge(float amount, bool electricVisual = false)
        {
            _gauge += amount;
            if (_gauge < _gaugeNeed) return false;
            _gauge = 0d;
            _gaugeNeed *= _rules.GaugeGrowth;
            _electricParalysis = electricVisual;
            _brain.Stun(_rules.StaggerSeconds, EnemyBrain.StunReason.BossStagger);
            return true;
        }

        // 이 계산을 사용하는 효과는 지정 시간이나 기본 시간에 약한 효과 배율을 적용합니다.
        float Seconds(StatusRequest request, float normal) =>
            (request.DurationOverride > 0f ? request.DurationOverride : normal) * (request.Weak ? _rules.WeakMultiplier : 1f);

        // 보스는 자기 속성의 상태 효과에 면역(SFR-008)
        bool IsOwnElement(StatusEffect effect)
        {
            switch (_brain.Data.Element)
            {
                case Element.Fire: return effect == StatusEffect.Burn;
                case Element.Water: return effect == StatusEffect.Wet;
                case Element.Earth: return effect == StatusEffect.Root;
                case Element.Wind: return effect == StatusEffect.Knockback;
                case Element.Electric: return effect == StatusEffect.Paralyze;
                case Element.Poison: return effect == StatusEffect.Poison;
                default: return false;
            }
        }

        /// <summary>원래 몸 색을 바꾼다(보스 연출이 오염 색을 넣을 때). 상태 효과 색은 이 색 위에 섞인다.</summary>
        public void SetBaseColor(Color color)
        {
            _baseColor = color;
            if (_body == null) return;
            color.a = _body.color.a;
            _body.color = color;
        }

        // 몸 색: 걸려 있는 효과 중 가장 최근에 걸린 것의 색을 섞는다. 다 풀리면 원래 색(투명도는 건드리지 않는다)
        void UpdateTint(float now)
        {
            if (_body == null) return;
            int shown = -1;
            for (int i = 0; i < _appliedAt.Length; i++)
                if (IsActive((StatusEffect)i, now) && (shown < 0 || _appliedAt[i] > _appliedAt[shown])) shown = i;
            Color c = shown < 0 ? _baseColor : Color.Lerp(_baseColor, ColorOf((StatusEffect)shown), _rules.TintStrength);
            c.a = _body.color.a;
            _body.color = c;
        }

        public bool IsPoisoned => _poisonStacks > 0 && Time.time < _poisonUntil;

        bool IsActive(StatusEffect effect, float now)
        {
            switch (effect)
            {
                case StatusEffect.Burn: return now < _burnUntil;
                case StatusEffect.Wet: return now < _wetUntil;
                case StatusEffect.Root: return now < _rootUntil;
                case StatusEffect.Paralyze: return now < _paralyzeUntil;
                case StatusEffect.Poison: return now < _poisonUntil;
                default: return false;   // 넉백은 바로 끝난다
            }
        }

        Color ColorOf(StatusEffect effect)
        {
            switch (effect)
            {
                case StatusEffect.Burn: return _rules.BurnColor;
                case StatusEffect.Wet: return _rules.WetColor;
                case StatusEffect.Root: return _rules.RootColor;
                case StatusEffect.Paralyze: return _rules.ParalyzeColor;
                default: return _rules.PoisonColor;
            }
        }

        bool Applied(StatusRequest request, string detail)
        {
            _appliedAt[(int)request.Effect] = Time.time;
            return Report(request, detail, true);
        }

        bool Report(StatusRequest request, string detail, bool applied)
        {
            Log($"{Names[(int)request.Effect]}{(request.Weak ? "(약한)" : "")} — {detail}");
            return applied;
        }

        void Log(string message)
        {
            if (LogToConsole) Debug.Log($"[상태] {_brain.Data.DisplayName}: {message}", this);
        }
    }
}
