using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>시험용 플레이어 대역. 진짜 플레이어(팀원 담당)가 생기면 지운다.
    /// WASD로 움직이고, 맞으면 콘솔에 적는다. 오브젝트에 "Player" 태그와 플레이어 층을 줘야 적이 알아본다.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class TestPlayerDummy : MonoBehaviour, IDamageable
    {
        [SerializeField] float _speed = 6f;
        [SerializeField] int _maxHp = 100;

        Rigidbody2D _rb;

        public int Hp { get; private set; }
        public bool IsAlive => Hp > 0;
        public Vector2 Position => _rb.position;

        void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            Hp = _maxHp;
        }

        void FixedUpdate()
        {
            Vector2 input = Vector2.zero;
            var kb = Keyboard.current;   // Input System. 레거시 Input.GetKey는 쓰지 않는다(프로젝트 설정상 예외가 난다)
            if (kb != null)
            {
                if (kb.wKey.isPressed) input.y += 1f;
                if (kb.sKey.isPressed) input.y -= 1f;
                if (kb.aKey.isPressed) input.x -= 1f;
                if (kb.dKey.isPressed) input.x += 1f;
            }
            RigidbodyUtil.SetVelocity(_rb, input.normalized * _speed);
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return false;
            Hp = Mathf.Max(0, Hp - info.Amount);
            string who = info.Source != null ? info.Source.name : "?";
            Debug.Log($"[피격] {who}의 {info.AttackName} · 피해 {info.Amount} · HP {Hp}/{_maxHp}");
            if (Hp == 0) Debug.Log("[쓰러짐] 시험용 플레이어. R로 되살린다");
            return true;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame) Hp = _maxHp;
        }
    }
}
