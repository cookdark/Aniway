using UnityEngine;

namespace AniWay
{
    /// <summary>교대 연출: 들어온 동물이 '펑' 하고 나타난 느낌 — 몸을 하얗게 번쩍이고, 크게 했다가 원래 크기로 돌아온다.
    /// PlayerPartyController.Swapped만 듣는다(관찰자 — 교대 규칙은 그대로). 손으로 바꾼 교대와 자동 교대 모두 같다.
    /// 작별 창에서 동물이 떠나 저절로 바뀔 때는 시간이 멈춰 있으므로(작별 창이 연다) 연출하지 않는다. 수치는 CombatFxData에 있다.</summary>
    [RequireComponent(typeof(PlayerPartyController))]
    public sealed class SwapFeedback : MonoBehaviour
    {
        [SerializeField] CombatFxData _fx;

        PlayerPartyController _party;

        void Awake() => _party = GetComponent<PlayerPartyController>();

        void OnEnable() => _party.Swapped += OnSwapped;

        void OnDisable() => _party.Swapped -= OnSwapped;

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
        }
    }
}
