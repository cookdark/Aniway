using System.Collections.Generic;
using UnityEngine;

namespace AniWay
{
    /// <summary>포물선 탄 하나(예: 거북이 물방울 포격). 던진 뒤에는 혼자 날아가 떨어진다 — 일반 투사체와 같은 규칙.
    /// 쏜 적이 마비되거나 쓰러져 사라져도 끝까지 날아가고, 떨어질 자리(착탄 원)를 떨어질 때까지 보여 준다. 도중에는 안 맞고 떨어진 원 안만 맞는다.
    /// 쏜 적을 가리키지 않는다: 필요한 값(피해·속성·이름·대상 층·위치·시간)은 던질 때 복사해 둔다.
    /// 구조: 루트(이 스크립트 + 착탄 원용 AttackTelegraph — 움직이지 않는다) / Shape(착탄 원 그림) / Drop(날아가는 그림 — 이것만 움직인다).</summary>
    public class LobProjectile : MonoBehaviour
    {
        [SerializeField] AttackTelegraph _landMark;   // 착탄 원. 쏜 적의 예고와 따로라서 적이 마비돼도 꺼지지 않는다
        [SerializeField] Transform _drop;             // 날아가는 그림

        static readonly List<IDamageable> _hits = new List<IDamageable>();

        /// <summary>떨어진 순간 그 자리를 알린다(보스 가스통이 장판을 까는 데 쓴다).</summary>
        public event System.Action<Vector2> Landed;

        /// <summary>모든 포물선 탄의 던진 순간 / 떨어진 순간. 연출만 듣는다(보스 가스통 그림).</summary>
        internal static event System.Action<LobProjectile> AnyThrown, AnyLanded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { AnyThrown = null; AnyLanded = null; }

        internal LobAttackData Data { get; private set; }   // 무엇을 던졌나(연출이 그림을 고를 때 본다)
        internal Transform Drop => _drop;
        internal Vector2 LandPoint => _land;

        // 던질 때 복사해 둔 값
        int _damage;
        Element _element;
        string _attackName;
        LayerMask _targetLayers;
        Vector2 _start, _land;
        float _landRadius, _flightTime, _height, _thrownAt;
        bool _flying;

        /// <summary>던진다. 이 순간의 값을 복사해 두고, 그 뒤로는 쏜 적도 공격 데이터도 다시 보지 않는다.
        /// fillElapsed: 던지기 예고가 이미 찬 시간. 떨어질 자리 원이 거기서 이어서 차올라 떨어지는 순간 한 번 꽉 찬다.</summary>
        public void Launch(LobAttackData data, float damageMultiplier, LayerMask targetLayers, Vector2 start, Vector2 land,
            bool showLandingMarker = true, float fillElapsed = 0f, Element warningElement = Element.None, bool bossPreview = false)
        {
            _damage = Mathf.RoundToInt(data.Damage * damageMultiplier);   // 난이도 피해 배율까지 던질 때 계산해 둔다
            _element = data.Element;
            _attackName = data.AttackName;
            _landRadius = data.LandRadius;
            _flightTime = Mathf.Max(0.01f, data.FlightTime);
            _height = data.Height;
            _targetLayers = targetLayers;
            _start = start;
            _land = land;
            _thrownAt = Time.time;
            _flying = true;
            Data = data;
            if (showLandingMarker)
            {
                _landMark.SetAnimalWarning(warningElement, bossPreview);
                _landMark.ShowCircle(land, _landRadius, followBody: false);
                _landMark.FillOver(fillElapsed + _flightTime, fillElapsed);   // 예고에서 찬 만큼 이어서, 떨어지는 순간 꽉 차게
            }
            _drop.position = start;
            AnyThrown?.Invoke(this);
        }

        void Update()
        {
            if (!_flying) return;
            float t = (Time.time - _thrownAt) / _flightTime;
            if (t >= 1f)
            {
                Land();
                return;
            }
            Vector2 ground = Vector2.Lerp(_start, _land, t);           // 땅 위 위치는 직선
            float h = 4f * _height * t * (1f - t);                      // 높이는 포물선(t = 0.5에서 가장 높다)
            _drop.position = new Vector3(ground.x, ground.y + h, 0f);
        }

        // 떨어진 원 안의 대상에게 피해를 주고 사라진다. 포물선은 벽을 넘으므로 벽 검사는 하지 않는다
        void Land()
        {
            _flying = false;
            if (_damage > 0) DealLandingDamage();
            Landed?.Invoke(_land);
            AnyLanded?.Invoke(this);
            float fadeSeconds = _landMark != null ? _landMark.CompleteAnimalWarning() : 0f;
            if (fadeSeconds > 0f) _drop.gameObject.SetActive(false);
            Destroy(gameObject, fadeSeconds);
        }

        void DealLandingDamage()
        {
            HitScan.Circle(_land, _landRadius, _targetLayers, _hits);
            for (int i = 0; i < _hits.Count; i++)
            {
                _hits[i].TakeDamage(new DamageInfo
                {
                    Amount = _damage,
                    Element = _element,
                    AttackName = _attackName,
                    Source = gameObject,                                   // 쏜 적 대신 이 탄 — 적은 이미 사라졌을 수 있다
                });
            }
        }
    }
}
