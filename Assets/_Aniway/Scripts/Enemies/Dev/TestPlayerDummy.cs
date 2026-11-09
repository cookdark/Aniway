using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>시험용 플레이어 대역. 진짜 플레이어(팀원 담당)와는 따로이고, 그 코드를 쓰지 않는다. 적 시험 씬(Test_EnemyTypes·Test_Enemy)에서 쓰므로 남긴다.
    /// WASD 이동 · 왼쪽 Shift 대시(팀 조작키와 같게. 대시 중 무적 — 맞아도 TakeDamage가 false를 돌려준다) · R 되살리기(HP 가득).
    /// 맞으면 Console에 적고, HP와 대시 준비는 화면 왼쪽 위에 보인다. 오브젝트에 "Player" 태그와 플레이어 층을 줘야 적이 알아본다.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class TestPlayerDummy : MonoBehaviour, IDamageable
    {
        [SerializeField] float _speed = 6f;
        [SerializeField] int _maxHp = 100;
        [Header("대시 — 거리·시간은 플레이어 담당의 대시 데이터와 같은 값, 재사용 대기 3초는 명세서")]
        [SerializeField] float _dashDistance = 3f;
        [SerializeField] float _dashSeconds = 0.2f;
        [SerializeField] float _dashCooldown = 3f;
        [Tooltip("대시(무적) 중 몸 색 — 영상에서 피한 순간이 보이게")]
        [SerializeField] Color _dashColor = new Color(0.4f, 0.9f, 1f);

        Rigidbody2D _rb;
        SpriteRenderer _sprite;
        Color _baseColor;
        Vector2 _move;                     // 이번 프레임의 WASD 방향(길이 0 또는 1)
        Vector2 _facing = Vector2.right;   // 마지막으로 움직인 방향 — 서서 대시하면 이쪽으로
        Vector2 _dashDir;
        float _dashUntil, _nextDashAt;

        public int Hp { get; private set; }
        public bool IsAlive => Hp > 0;
        public Vector2 Position => _rb.position;
        bool IsDashing => Time.time < _dashUntil;

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _sprite = GetComponent<SpriteRenderer>();
            if (_sprite != null) _baseColor = _sprite.color;
            Hp = _maxHp;
        }

        // 입력은 Update에서 읽는다(눌린 순간을 보는 wasPressedThisFrame은 Update에서 정확하다). 몸을 옮기는 것은 FixedUpdate
        void Update()
        {
            var kb = Keyboard.current;   // Input System. 레거시 Input.GetKey는 쓰지 않는다(프로젝트 설정상 예외가 난다)
            if (kb == null) return;
            _move = Vector2.zero;
            if (kb.wKey.isPressed) _move.y += 1f;
            if (kb.sKey.isPressed) _move.y -= 1f;
            if (kb.aKey.isPressed) _move.x -= 1f;
            if (kb.dKey.isPressed) _move.x += 1f;
            _move = _move.normalized;
            if (_move != Vector2.zero) _facing = _move;
            if (kb.leftShiftKey.wasPressedThisFrame) TryDash();
            if (kb.rKey.wasPressedThisFrame) Hp = _maxHp;
            if (_sprite != null) _sprite.color = IsDashing ? _dashColor : _baseColor;
        }

        // 대시 중이면 정한 시간 동안 거리 ÷ 시간의 속도로(3m ÷ 0.2초 = 초당 15m), 아니면 걷는다. 쓰러지면 서 있는다
        void FixedUpdate()
        {
            Vector2 v = Vector2.zero;
            if (IsDashing) v = _dashDir * (_dashDistance / _dashSeconds);
            else if (IsAlive) v = _move * _speed;
            RigidbodyUtil.SetVelocity(_rb, v);
        }

        // 재사용 대기는 누른 순간부터 센다
        void TryDash()
        {
            if (!IsAlive || Time.time < _nextDashAt) return;
            _dashDir = _facing;
            _dashUntil = Time.time + _dashSeconds;
            _nextDashAt = Time.time + _dashCooldown;
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return false;
            string who = info.Source != null ? info.Source.name : "?";
            if (IsDashing)   // 대시 중 무적(명세서 SFR-004): 피해를 받지 않았다고 false를 돌려준다
            {
                Debug.Log($"[회피] 대시 중 무적 — {who}의 {info.AttackName} 피해 없음");
                return false;
            }
            Hp = Mathf.Max(0, Hp - info.Amount);
            Debug.Log($"[피격] {who}의 {info.AttackName} · 피해 {info.Amount} · HP {Hp}/{_maxHp}");
            if (Hp == 0) Debug.Log("[쓰러짐] 시험용 플레이어. R로 되살린다");
            return true;
        }

        // 화면 왼쪽 위: HP 막대 + 글자, 대시 준비 상태(시험용 — 진짜 UI는 디자인 담당)
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = DebugGui.Scale;
            bool en = DebugGui.English;
            var bar = new Rect(20f * k, 20f * k, 280f * k, 18f * k);
            DebugGui.Box(bar, new Color(0f, 0f, 0f, 0.65f));
            Rect fill = bar;
            fill.width *= (float)Hp / _maxHp;
            DebugGui.Box(fill, new Color(0.4f, 0.95f, 0.5f));
            string hp = en ? $"Test player HP {Hp}/{_maxHp}" : $"시험용 플레이어 HP {Hp}/{_maxHp}";
            DebugGui.Text(new Rect(bar.x, bar.yMax + 4f * k, 600f * k, 30f * k), hp, Color.white, 20, TextAnchor.UpperLeft);
            DebugGui.Text(new Rect(bar.x, bar.yMax + 32f * k, 600f * k, 30f * k), DashText(en), new Color(0.6f, 0.92f, 1f), 18, TextAnchor.UpperLeft);
        }

        string DashText(bool en)
        {
            if (!IsAlive) return en ? "Down — press R to revive" : "쓰러짐 — R로 되살리기";
            if (IsDashing) return en ? "Dashing (invulnerable)" : "대시 중(무적)";
            float wait = _nextDashAt - Time.time;
            if (wait > 0f) return en ? $"Dash in {wait:0.0}s" : $"대시 {wait:0.0}초 뒤";
            return en ? "Dash ready (Shift)" : "대시 준비(Shift)";
        }
    }
}
