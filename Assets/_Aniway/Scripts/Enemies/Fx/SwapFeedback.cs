using UnityEngine;

namespace AniWay
{
    /// <summary>교대 연출. 알림만 듣는다(관찰자 — 교대 규칙은 그대로). 손으로 바꾼 교대와 자동 교대 모두 같다.
    /// 교대(Swapped): 들어온 동물이 '펑' — 몸을 하얗게 번쩍이고, 크게 했다가 원래 크기로. 자동 교대면 화면을 아주 약하게 흔든다.
    /// 교대 공격(AttackPerformed): 터진 자리에 발밑 연기 + 교대 공격 반지름까지 퍼지는 고리(들어온 동물의 속성 색).
    /// 작별 창에서 동물이 떠나 저절로 바뀔 때는 시간이 멈춰 있고 교대 공격도 없으므로 연출하지 않는다. 수치는 CombatFxData에 있다.</summary>
    [RequireComponent(typeof(PlayerPartyController))]
    public sealed class SwapFeedback : MonoBehaviour
    {
        const int DiscOrder = 8;   // 옅은 원은 몸(정렬 10) 뒤에 — 몸을 덮지 않게

        [SerializeField] CombatFxData _fx;
        [Tooltip("속성 색을 읽어 올 팔레트(HUD와 같은 색)")]
        [SerializeField] ElementPalette _palette;

        PlayerPartyController _party;
        PlayerSwapAttack _attack;

        void Awake()
        {
            _party = GetComponent<PlayerPartyController>();
            _attack = GetComponent<PlayerSwapAttack>();
        }

        void OnEnable()
        {
            _party.Swapped += OnSwapped;
            if (_attack != null) _attack.AttackPerformed += OnAttack;
        }

        void OnDisable()
        {
            _party.Swapped -= OnSwapped;
            if (_attack != null) _attack.AttackPerformed -= OnAttack;
        }

        void OnSwapped(int previous, int index, bool automatic)
        {
            SpriteRenderer body = _party.BodyRenderer;
            if (_fx == null || body == null) return;
            // 교대가 몸 크기를 동물에 맞게 새로 정했다 → 맞음 찌그러뜨림이 도는 중이어도 '원래 크기'를 다시 잰다
            SquashPunch squash = SquashPunch.On(body.transform);
            squash.Rebase();
            if (Time.timeScale <= 0f) return;
            SpriteFlash flash = SpriteFlash.On(body, _fx.FlashMaterial);
            if (flash != null) flash.Flash(_fx.SwapFlashColor, _fx.SwapFlashSeconds);
            squash.Play(Vector2.one * _fx.SwapPopScale, _fx.SwapPopSeconds);
            if (automatic) ScreenShake.Play(_fx.AutoSwapShakeSeconds, _fx.AutoSwapShakeAmplitude);
        }

        // 교대 공격은 들어온 동물로 바꾼 직후에 터진다 → 지금 동물의 속성이 곧 공격 속성이다
        void OnAttack()
        {
            if (_fx == null) return;
            Vector2 at = _attack.LastAttackPosition;
            float radius = _attack.LastAttackRadius;
            if (_fx.SwapSmoke != null) Instantiate(_fx.SwapSmoke, at, Quaternion.identity);   // 다 끝나면 스스로 지워진다(프리팹 설정)
            Color color = ElementColor();
            FxBurst.Spawn(_fx.RingSprite, at, color, radius, _fx.SwapRingSeconds);
            color.a *= _fx.SwapDiscAlpha;
            FxBurst.Spawn(_fx.DiscSprite, at, color, radius, _fx.SwapRingSeconds, 0f, DiscOrder);
        }

        Color ElementColor()
        {
            PlayerAnimalState state = _party.CurrentState;
            ElementPalette.Entry entry = _palette != null && state != null ? _palette.Find(state.Data.Element) : null;
            return entry != null ? entry.Color : Color.white;
        }
    }
}
