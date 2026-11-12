using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>HUD 오른쪽 아래의 원 하나(큰 스킬 원 · 보조 스킬 원 · 대시 원): 그림 + 재사용 대기 부채꼴 + 남은 초 + (큰 원만) 잠김 그림·빈 테두리.
    /// 재사용 대기: 그림 위에 같은 그림을 어둡게 덮고 '채우기(원형)'로 남은 비율만큼만 보인다 → 밝은 부분이 12시부터 시계 방향으로 넓어진다.
    /// 전체 대기 시간은 몰라도 된다: 대기가 새로 시작될 때(남은 시간이 늘었을 때)의 남은 시간을 기억해 '지금 ÷ 처음'으로 그린다.
    /// 무엇을 보일지는 StageHudParty가 정해서 넘긴다.</summary>
    public sealed class HudSkillSlotView : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [Tooltip("재사용 대기 덮개(그림과 같은 그림을 어둡게, 채우기 방식 원형)")]
        [SerializeField] private Image _cooldown;
        [SerializeField] private TMP_Text _seconds;
        [Tooltip("교대 직후 사용 제한 때 켜는 자물쇠 그림(큰 스킬 원만)")]
        [SerializeField] private GameObject _lock;
        [Tooltip("테두리 그림. 스킬이 없으면 빈 테두리 그림으로 바꾼다(큰 스킬 원만)")]
        [SerializeField] private Image _ring;
        [SerializeField] private Sprite _ringFull, _ringEmpty;
        [SerializeField] private Color _lowSatietyIcon = new Color(0.45f, 0.45f, 0.45f, 1f);
        [SerializeField] private Color _lowSatietyText = new Color(1f, 0.42f, 0.36f);
        [SerializeField] private Color _secondsText = new Color(0.97f, 0.95f, 0.9f);
        [Tooltip("잠겼을 때 남은 초를 자물쇠 아래 이 높이에 쓴다(원 가운데 = 0)")]
        [SerializeField] private float _lockSecondsY = -44f;

        private Sprite _lastIcon;
        private float _lastRemaining, _cooldownStart;

        /// <summary>icon: 원 안 그림(없으면 빈 원). cooldown: 남은 재사용 대기(초). locked: 교대 직후 사용 제한. lowSatiety: 포만감이 모자라 못 쓴다.
        /// lockSeconds: 잠김이 풀리기까지 남은 초(모르면 0 — 자물쇠만 보인다).</summary>
        public void Show(Sprite icon, float cooldown, bool locked, bool lowSatiety, Sprite ringArt = null, float lockSeconds = 0f)
        {
            _icon.sprite = icon;
            _icon.enabled = icon != null;
            if (_ring != null)
                _ring.sprite = icon != null ? (ringArt != null ? ringArt : _ringFull) : (_ringEmpty != null ? _ringEmpty : _ringFull);
            // 다른 스킬로 바뀌었거나 남은 시간이 늘었다 = 대기가 새로 시작됐다 → 그때의 남은 시간이 '처음'
            if (icon != _lastIcon || cooldown > _lastRemaining + 0.01f) _cooldownStart = cooldown;
            _lastIcon = icon;
            _lastRemaining = cooldown;
            bool cooling = icon != null && cooldown > 0f && _cooldownStart > 0f;

            // 잠김과 재사용 대기가 같이 걸리면 더 오래 남은 쪽 하나만 보인다: 대기가 길면 가운데 숫자만, 잠김이 길면 자물쇠와 그 아래 초만.
            // 잠김이 얼마나 남았는지 모르면(lockSeconds 0 — 보스 효과) 자물쇠를 보인다
            bool showLock = locked && icon != null && !(cooling && lockSeconds > 0f && cooldown > lockSeconds);
            bool showCooling = cooling && !showLock;
            if (_lock != null) _lock.SetActive(showLock);
            _cooldown.sprite = icon;
            _cooldown.enabled = showCooling;
            if (showCooling) _cooldown.fillAmount = Mathf.Clamp01(cooldown / _cooldownStart);

            bool dim = lowSatiety && !cooling && !locked && icon != null;
            _icon.color = dim ? _lowSatietyIcon : Color.white;
            bool lockTimer = showLock && lockSeconds > 0f;
            _seconds.text = lockTimer ? $"{lockSeconds:0.0}" : showLock ? "" : showCooling ? $"{cooldown:0.0}" : dim ? "포만감 부족" : "";
            _seconds.color = dim ? _lowSatietyText : _secondsText;
            _seconds.rectTransform.anchoredPosition = new Vector2(0f, lockTimer ? _lockSecondsY : 0f);   // 자물쇠 그림을 가리지 않게 아래로
        }
    }
}
