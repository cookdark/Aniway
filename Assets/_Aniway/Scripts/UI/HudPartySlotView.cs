using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>HUD 아래 왼쪽의 파티 칸 하나: 번호 배지 · 동물 그림 · 이름 · 속성 아이콘 · HP 막대 · 포만감 막대 · 상태 표시.
    /// 조작 중인 칸은 큰 칸 그림, 나머지는 보통 칸 그림이다. 칸 안 부품은 조작 중 칸 크기로 한 벌 만들어 두고(_body),
    /// 보통 칸에서는 묶음째 줄인다(보통 칸 너비 ÷ 큰 칸 너비 ≈ 0.835) — 시안의 보통 칸 부품이 그 비율로 작아서다.
    /// 무엇을 보일지는 StageHudParty가 정해서 넘긴다.</summary>
    public sealed class HudPartySlotView : MonoBehaviour
    {
        [SerializeField] private HudSkin _skin;
        [SerializeField] private Image _frame;
        [Tooltip("칸 안 부품 묶음(조작 중 칸 크기). 보통 칸에서는 이 묶음을 줄인다")]
        [SerializeField] private RectTransform _body;
        [SerializeField] private Vector2 _activeSize = new Vector2(227.2f, 148.8f);
        [SerializeField] private Vector2 _normalSize = new Vector2(189.6f, 124.8f);
        [SerializeField] private TMP_Text _number, _name, _hpText, _hungerText, _status, _wait;
        [SerializeField] private Image _portrait, _element, _hpFill, _hungerFill, _shade;
        [SerializeField] private GameObject _bars;
        [Header("동물 그림 배율(그림 1px을 화면 몇 칸으로) — 픽셀이 고르지 않아 보이면 정수배(2·1.5)로")]
        [SerializeField] private float _portraitScaleActive = 1.7f;
        [SerializeField] private float _portraitScaleNormal = 1.42f;
        [Header("상태 색")]
        [SerializeField] private Color _defeatedShade = new Color(0f, 0f, 0f, 0.7f);
        [SerializeField] private Color _farewellShade = new Color(0.25f, 0.25f, 0.25f, 0.8f);
        [SerializeField] private Color _waitShade = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField] private Color _defeatedText = new Color(1f, 0.42f, 0.36f);
        [SerializeField] private Color _farewellText = new Color(0.8f, 0.8f, 0.8f);
        [SerializeField] private Color _hungerTextOnBar = new Color(0.16f, 0.08f, 0.02f);
        [SerializeField] private Color _hungerTextOnEmpty = new Color(0.95f, 0.95f, 0.97f);
        [SerializeField] private Color _starvedText = new Color(1f, 0.35f, 0.3f);

        private const float RecoverySeconds = .65f;
        private const float FillSeconds = .25f;
        private static readonly Color RecoveryTint = new Color(.51f, 1f, .82f);
        private static readonly Color BlessingTint = new Color(1f, .92f, .60f);
        private float _recoveryStarted = float.NegativeInfinity;
        private float _previousHpRatio;
        private int _recoveredHp;
        private bool _blessing;
        private HudHealSparkles _healSparkles;

        Element _tooltipElement;
        ElementPalette _tooltipPalette;
        bool _tooltipDevour;
        int _tooltipPoisonStacks = 1;

        public RectTransform Rect => (RectTransform)transform;

        void Awake() => EffectTooltip.Bind(_element, _name.font,
            () => EffectTooltip.PartyElementInfo(_tooltipElement, _tooltipPalette, _tooltipDevour, _tooltipPoisonStacks));

        // withDevour: 이 동물이 조작 중일 때 포식 스킬에 붙는 효과 한 줄을 보일지(작별로 떠난 칸은 끔)
        internal void SetTooltipElement(Element element, ElementPalette palette, bool withDevour = false, int poisonStacks = 1)
        {
            _tooltipElement = element;
            _tooltipPalette = palette;
            _tooltipDevour = withDevour;
            _tooltipPoisonStacks = poisonStacks;
        }

        internal void PlayBlessing(PlayerAnimalState state) => PlayRecovery(state, state.Hp, blessing: true);

        internal void PlayRecovery(PlayerAnimalState state, int previousHp, bool blessing = false)
        {
            float previousRatio = previousHp / (float)state.MaxHp;
            if (!blessing && Time.unscaledTime - _recoveryStarted < FillSeconds)
                previousRatio = Mathf.Min(previousRatio, _hpFill.fillAmount);
            _previousHpRatio = previousRatio;
            _recoveredHp = state.Hp;
            _blessing = blessing;
            _recoveryStarted = Time.unscaledTime;
            if (_healSparkles == null) _healSparkles = HudHealSparkles.Create(_portrait.rectTransform);
        }

        /// <summary>index: 칸 번호(0부터). state가 null이면 빈 칸. current: 지금 조작 중. swapWait: 교대 대기 남은 초(0이면 대기 없음).</summary>
        public void Show(int index, PlayerAnimalState state, AnimalCardData card, bool current, float swapWait)
        {
            Rect.sizeDelta = current ? _activeSize : _normalSize;
            _frame.sprite = current ? _skin.SlotActive : _skin.SlotNormal;
            float bodyScale = current ? 1f : _normalSize.x / _activeSize.x;
            _body.localScale = new Vector3(bodyScale, bodyScale, 1f);
            // 막대 숫자만은 줄이지 않는다: 작게 줄이면 어두운 외곽선이 가는 획을 덮어 흰 글자가 어둡게 보인다 → 묶음 배율을 되돌려 조작 중 칸과 같은 크기로
            var textScale = new Vector3(1f / bodyScale, 1f / bodyScale, 1f);
            _hpText.rectTransform.localScale = textScale;
            _hungerText.rectTransform.localScale = textScale;
            _number.text = (index + 1).ToString();
            if (state == null)
            {
                ShowEmpty();
                return;
            }

            _name.text = state.Data.DisplayName;
            ShowPortrait(card != null ? card.Portrait : null, (current ? _portraitScaleActive : _portraitScaleNormal) / bodyScale);
            Sprite element = _skin.ElementIcon(state.Data.Element);
            _element.sprite = element;
            _element.enabled = element != null;

            string status = StatusText(state.Status);
            bool waiting = status.Length == 0 && swapWait > 0f;
            _status.text = status;
            _status.color = state.Status == PlayerAnimalStatus.Defeated ? _defeatedText : _farewellText;
            _wait.text = waiting ? $"{swapWait:0.0}초" : "";
            _shade.color = state.Status == PlayerAnimalStatus.Defeated ? _defeatedShade
                : status.Length > 0 ? _farewellShade
                : waiting ? _waitShade : Color.clear;
            _bars.SetActive(status.Length == 0);
            if (status.Length == 0) ShowBars(state, current);
            else if (_healSparkles != null) _healSparkles.enabled = false;
        }

        // HP는 흰 글자. 포만감은 막대가 반 넘게 차 있으면 어두운 글자(밝은 노란 막대 위), 아니면 밝은 글자, 0이면 빨간 '0 · 고갈'
        private void ShowBars(PlayerAnimalState state, bool current)
        {
            float recoveryAge = Time.unscaledTime - _recoveryStarted;
            float hpRatio = state.Hp / (float)state.MaxHp;
            // 회복분만 부드럽게 채웁니다. 연출 중 피해를 받으면 즉시 실제 HP 위치로 이동합니다.
            _hpFill.fillAmount = state.Hp == _recoveredHp && recoveryAge < FillSeconds
                ? Mathf.SmoothStep(_previousHpRatio, hpRatio, recoveryAge / FillSeconds)
                : hpRatio;
            _hpText.text = $"{state.Hp}/{state.MaxHp}";
            float hunger = state.MaximumSatiety > 0f ? state.Satiety / state.MaximumSatiety : 0f;
            _hungerFill.fillAmount = hunger;
            bool starved = state.Satiety <= 0f;
            _hungerText.text = starved ? "0 · 고갈" : $"{state.Satiety:0}";
            float pulse = current ? .5f + .5f * Mathf.Sin(Time.unscaledTime * 4.5f) : .35f;
            _hungerText.color = starved
                ? Color.Lerp(_starvedText, new Color(1f, .85f, .51f), pulse)
                : hunger >= 0.5f ? _hungerTextOnBar : _hungerTextOnEmpty;
            Color portrait = starved ? new Color(.79f, .70f, .66f) : Color.white;
            float flash = 1f - Mathf.SmoothStep(0f, 1f, recoveryAge / RecoverySeconds);
            _portrait.color = Color.Lerp(portrait, _blessing ? BlessingTint : RecoveryTint, flash);
            if (_healSparkles != null) _healSparkles.Show(recoveryAge / RecoverySeconds, _blessing);
        }

        private void ShowEmpty()
        {
            _name.text = "빈 칸";
            ShowPortrait(null, 1f);
            _element.enabled = false;
            _status.text = _wait.text = "";
            _shade.color = _farewellShade;
            _bars.SetActive(false);
            if (_healSparkles != null) _healSparkles.enabled = false;
        }

        // 그림 1px = 화면 scale칸(묶음 배율을 나눠 넣어서, 보통 칸에서도 화면에서는 정한 배율이 된다)
        private void ShowPortrait(Sprite sprite, float scale)
        {
            _portrait.color = Color.white;
            _portrait.sprite = sprite;
            _portrait.enabled = sprite != null;
            if (sprite != null) _portrait.rectTransform.sizeDelta = sprite.rect.size * scale;
        }

        private static string StatusText(PlayerAnimalStatus status) => status switch
        {
            PlayerAnimalStatus.Defeated => "전투 불능",
            PlayerAnimalStatus.Consumed => "포식",
            PlayerAnimalStatus.Returned => "귀향",
            _ => "",
        };
    }
}
