using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>동물 카드 한 장(피그마 '동물 카드 컴포넌트'의 가로 카드). 같은 프리팹을 두 가지로 쓴다.
    /// 고를 카드: 그림·이름·'HP · 이동 ×n · 속성'·기본공격·스킬·습성 + 고른 번호.
    /// '이번 판의 적' 카드: 오염 색 그림·이름·속성·적 성향(누를 수 없음).
    /// 글자 크기·색·자리는 프리팹에서 바꾸고, 여기서는 내용만 넣는다.</summary>
    [RequireComponent(typeof(Button))]
    public class AnimalCard : MonoBehaviour
    {
        [Header("공통")]
        [SerializeField] Image _portrait;
        [Tooltip("그림 1px을 카드에서 몇 칸으로 그릴지. 카드와 같이 줄고 늘어서 1080p는 3배·720p는 2배(정수배라 또렷), 900p는 2.5배")]
        [SerializeField, Min(0.1f)] float _portraitScale = 3f;
        [Tooltip("그림이 있을 때 그림에 곱하는 색(보통 흰색 = 그대로)")]
        [SerializeField] Color _portraitTint = Color.white;
        [SerializeField] Sprite _corruptedFrame;
        [SerializeField] Color _corruptedName = new Color(.72f, .52f, .83f);
        Image _face;
        Sprite _normalFrame;
        Color _normalName;
        Vector2 _portraitAt;
        ElementPalette _tooltipPalette;
        Element _tooltipElement;
        [SerializeField] TMP_Text _name;
        [Tooltip("'HP 100 · 이동 ×1.0 · 불' 줄. 적 카드는 속성만")]
        [SerializeField] TMP_Text _stats;
        [Tooltip("속성 아이콘. 속성 글자 바로 뒤에 붙는다")]
        [SerializeField] Image _elementIcon;
        [Tooltip("속성 아이콘 높이(카드 칸). 너비는 그림 비율대로")]
        [SerializeField, Min(1f)] float _iconHeight = 28f;
        [Tooltip("'이동 ×n'의 기준 속도(m/s, 시험값): 동물 이동 속도 ÷ 이 값. 동물 데이터가 0이면 몸 기본값인 이 값으로 본다")]
        [SerializeField, Min(0.1f)] float _baseMoveSpeed = 5f;

        [Header("고를 카드")]
        [Tooltip("기본공격·스킬·습성 줄을 묶은 오브젝트. 적 카드에서는 숨긴다")]
        [SerializeField] GameObject _playerOnly;
        [Tooltip("'기본공격 …' 줄. 맨 앞 '기본공격'은 아래 색으로 굵게 붙는다")]
        [SerializeField] TMP_Text _basicLine;
        [SerializeField] Color _basicLabelColor = new Color(0.98f, 0.86f, 0.55f);
        [SerializeField] TMP_Text _skillLabel;
        [SerializeField] TMP_Text _skillName;
        [SerializeField] TMP_Text _skillLine;
        [SerializeField] TMP_Text _traitLabel;
        [SerializeField] TMP_Text _traitName;
        [SerializeField] TMP_Text _traitLine;
        [Tooltip("고르면 켜는 테두리")]
        [SerializeField] GameObject _selectedBorder;
        [Tooltip("고른 번호(1·2·3) 표시")]
        [SerializeField] GameObject _numberBadge;
        [SerializeField] TMP_Text _number;

        [Header("적 카드")]
        [Tooltip("적 성향 줄을 묶은 오브젝트. 고를 카드에서는 숨긴다")]
        [SerializeField] GameObject _enemyOnly;
        [SerializeField] TMP_Text _enemyStyle;

        public event Action<AnimalCard> Clicked;

        void Awake()
        {
            var button = GetComponent<Button>();
            CacheAppearance(button);
            button.onClick.AddListener(() => Clicked?.Invoke(this));
            if (_elementIcon != null)
                EffectTooltip.Bind(_elementIcon, _stats.font, () => EffectTooltip.ElementInfo(_tooltipElement, _tooltipPalette));
        }

        void CacheAppearance(Button button)
        {
            if (_face != null) return;
            _face = button.image;
            _normalFrame = _face.sprite;
            _normalName = _name.color;
            _portraitAt = _portrait.rectTransform.anchoredPosition;
        }

        internal void SetCorrupted(AnimalCardData data, ElementPalette palette, int number, bool corrupted,
            FieldGuideAssets fieldGuide)
        {
            var button = GetComponent<Button>();
            CacheAppearance(button);
            button.interactable = !corrupted;
            _face.sprite = corrupted && _corruptedFrame != null ? _corruptedFrame : _normalFrame;
            _name.text = corrupted ? $"실험체 {number:00}" : data.Animal.DisplayName;
            _name.color = corrupted ? _corruptedName : _normalName;
            bool hasCorruptedPortrait = corrupted && data.CorruptedPortrait != null;
            Sprite portrait = hasCorruptedPortrait ? data.CorruptedPortrait : GetSelectionPortrait(data);
            SetPortrait(portrait, portrait != null ? _portraitTint : data.Animal.BodyColor,
                corrupted && !hasCorruptedPortrait ? palette.CorruptedTint : Color.white,
                hasCorruptedPortrait || data.SelectionPortrait != null);

            if (corrupted) ShowEnemySelectionDetails(data, palette, fieldGuide);
            else ShowPlayerDetails(data, palette);
        }

        /// <summary>고를 카드로 보인다.</summary>
        public void Show(AnimalCardData data, ElementPalette palette)
        {
            ShowCommon(data, palette, false);
            ShowPlayerDetails(data, palette);
            SetOrder(0);
        }

        void ShowPlayerDetails(AnimalCardData data, ElementPalette palette)
        {
            _tooltipPalette = palette;
            _tooltipElement = data.Animal.Element;
            _playerOnly.SetActive(true);
            _enemyOnly.SetActive(false);
            _basicLine.gameObject.SetActive(true);
            SetAttackColumns(false);
            _stats.text = $"HP {Hp(data.Animal)} · 이동 ×{MoveRatio(data.Animal)}{ElementText(data.Animal.Element, palette, " · ")}";
            PlaceIcon(IconOf(data.Animal.Element, palette));
            _basicLine.text = $"<b><color=#{ColorUtility.ToHtmlStringRGB(_basicLabelColor)}>기본공격</color></b>  {data.BasicAttackLine}";
            _skillLabel.text = "스킬";
            _skillName.text = data.SkillName;
            _skillLine.text = data.SkillLine;
            _traitLabel.text = "습성";
            _traitName.text = data.TraitName;
            _traitLine.text = data.TraitLine;
        }

        void ShowEnemySelectionDetails(AnimalCardData data, ElementPalette palette, FieldGuideAssets fieldGuide)
        {
            _tooltipPalette = palette;
            _tooltipElement = data.Animal.Element;
            if (fieldGuide == null || !fieldGuide.TryGetEnemy(data.Animal.AnimalId, out var enemy, out var entry))
            {
                _playerOnly.SetActive(false);
                _enemyOnly.SetActive(true);
                _stats.text = ElementText(data.Animal.Element, palette, "");
                PlaceIcon(IconOf(data.Animal.Element, palette));
                _enemyStyle.text = data.EnemyStyle;
                return;
            }

            // Stage 1 uses the enemy asset's default difficulty for normal enemies.
            float hpMultiplier = enemy.Difficulty != null ? enemy.Difficulty.HpMultiplier : 1f;
            int hp = Mathf.Max(1, Mathf.RoundToInt(enemy.MaxHp * hpMultiplier));
            _stats.text = $"HP {hp} · 이동 ×{MoveRatio(enemy.MoveSpeed)}{ElementText(enemy.Element, palette, " · ")}";
            _tooltipElement = enemy.Element;
            PlaceIcon(IconOf(enemy.Element, palette));

            _playerOnly.SetActive(true);
            _enemyOnly.SetActive(false);
            _basicLine.gameObject.SetActive(false);
            var (basic, skill) = data.Animal.AnimalId == "Platypus"
                ? (entry.Second, entry.First)
                : (entry.First, entry.Second);

            _skillLabel.text = "기본공격";
            _skillName.text = basic.Name;
            _skillLine.text = basic.Description;
            _traitLabel.text = "스킬";
            _traitName.text = skill.Name;
            _traitLine.text = skill.Description;
            SetAttackColumns(true);
        }

        /// <summary>'이번 판의 적' 카드로 보인다. 누를 수 없고 마우스를 올려도 테두리가 없다.</summary>
        public void ShowAsEnemy(AnimalCardData data, ElementPalette palette)
        {
            ShowCommon(data, palette, true);
            _tooltipPalette = palette;
            _tooltipElement = data.Animal.Element;
            _stats.text = ElementText(data.Animal.Element, palette, "");   // 적 HP는 동물 HP와 다르므로 속성만
            PlaceIcon(IconOf(data.Animal.Element, palette));
            _enemyStyle.text = data.EnemyStyle;
            SetOrder(0);
            GetComponent<Button>().enabled = false;
            var hover = GetComponent<MenuButton>();
            if (hover != null) hover.enabled = false;
        }

        /// <summary>고른 번호를 보인다. 0이면 안 고른 카드.</summary>
        public void SetOrder(int order)
        {
            bool picked = order > 0;
            _selectedBorder.SetActive(picked);
            _numberBadge.SetActive(picked);
            _number.text = picked ? order.ToString() : "";
        }

        void ShowCommon(AnimalCardData data, ElementPalette palette, bool asEnemy)
        {
            CacheAppearance(GetComponent<Button>());
            PlayerAnimalData animal = data.Animal;
            _name.text = animal.DisplayName;
            // 그림이 아직 없으면 몸 색 상자로 대신한다. 적이면 오염 색을 곱한다
            Sprite portrait = asEnemy ? data.Portrait : GetSelectionPortrait(data);
            SetPortrait(portrait, portrait != null ? _portraitTint : animal.BodyColor,
                asEnemy ? palette.CorruptedTint : Color.white, !asEnemy && data.SelectionPortrait != null);
            _playerOnly.SetActive(!asEnemy);
            _enemyOnly.SetActive(asEnemy);
        }

        void SetAttackColumns(bool enemy)
        {
            float left = _skillLabel.rectTransform.offsetMin.x;
            float right = enemy ? -left : _basicLine.rectTransform.offsetMax.x;
            const float playerLabelWidth = 44f;
            const float playerTitleGap = 4f;
            float labelEnd = left + (enemy ? 76f : playerLabelWidth);
            float titleGap = enemy
                ? playerLabelWidth + playerTitleGap - _skillLabel.GetPreferredValues("스킬").x
                : playerTitleGap;

            SetHorizontalBounds(_skillLabel.rectTransform, left, labelEnd);
            SetHorizontalBounds(_traitLabel.rectTransform, left, labelEnd);
            float basicTitleStart = enemy ? left + _skillLabel.GetPreferredValues().x : labelEnd;
            float skillTitleStart = enemy ? left + _traitLabel.GetPreferredValues().x : labelEnd;
            SetHorizontalBounds(_skillName.rectTransform, basicTitleStart + titleGap, right);
            SetHorizontalBounds(_traitName.rectTransform, skillTitleStart + titleGap, right);
            SetHorizontalBounds(_skillLine.rectTransform, left, right);
            SetHorizontalBounds(_traitLine.rectTransform, left, right);
        }

        static void SetHorizontalBounds(RectTransform rect, float left, float right)
        {
            rect.offsetMin = new Vector2(left, rect.offsetMin.y);
            rect.offsetMax = new Vector2(right, rect.offsetMax.y);
        }

        static Sprite GetSelectionPortrait(AnimalCardData data)
            => data.SelectionPortrait != null ? data.SelectionPortrait : data.Portrait;

        void SetPortrait(Sprite sprite, Color color, Color tint, bool cropped)
        {
            _portrait.sprite = sprite;
            Vector2 source = sprite != null ? sprite.rect.size : new Vector2(48f, 48f);
            float scale = cropped ? Mathf.Min(140f / source.x, 120f / source.y) : _portraitScale;
            Vector2 size = source * scale;
            _portrait.rectTransform.sizeDelta = size;
            // 여백을 잘라낸 초상도 48px 기본 초상의 발밑에 맞춥니다.
            Vector2 position = _portraitAt;
            if (cropped) position.y += size.y * .5f - 24f * _portraitScale;
            _portrait.rectTransform.anchoredPosition = position;
            _portrait.color = color * tint;
        }

        static Sprite IconOf(Element kind, ElementPalette palette)
        {
            ElementPalette.Entry element = palette.Find(kind);
            return element != null ? element.Icon : null;
        }

        // 속성 아이콘을 속성 글자 바로 뒤에 붙인다. 글자 길이가 카드마다 달라서 실제로 그려진 글자의 오른쪽 끝을 잰다
        void PlaceIcon(Sprite icon)
        {
            if (_elementIcon == null) return;
            _elementIcon.gameObject.SetActive(icon != null);
            if (icon == null) return;
            _elementIcon.sprite = icon;
            var rect = (RectTransform)_elementIcon.transform;
            rect.sizeDelta = new Vector2(_iconHeight * icon.rect.width / icon.rect.height, _iconHeight);
            _stats.ForceMeshUpdate(true);                                   // 꺼져 있어도 글자 모양을 지금 계산
            var stats = (RectTransform)_stats.transform;
            float right = _stats.textInfo.characterCount > 0 ? _stats.textBounds.max.x : -stats.rect.width * 0.5f;
            const float Gap = 6f;
            rect.anchoredPosition = new Vector2(stats.anchoredPosition.x + right + Gap + rect.sizeDelta.x * 0.5f, stats.anchoredPosition.y);
        }

        static string Hp(PlayerAnimalData animal) => animal.HealthData != null ? animal.HealthData.MaxHp.ToString() : "-";

        // 소수 둘째 자리까지, 0은 빼고(1.0 · 0.94 · 1.06). 나라 설정과 상관없이 점(.)을 쓴다
        string MoveRatio(PlayerAnimalData animal) =>
            MoveRatio(animal.MoveSpeed > 0f ? animal.MoveSpeed : _baseMoveSpeed);

        string MoveRatio(float speed) => (speed / _baseMoveSpeed).ToString("0.0#", CultureInfo.InvariantCulture);

        // 속성 이름을 속성 색으로
        static string ElementText(Element kind, ElementPalette palette, string prefix)
        {
            ElementPalette.Entry element = palette.Find(kind);
            return element != null ? $"{prefix}<color=#{ColorUtility.ToHtmlStringRGB(element.Color)}>{element.DisplayName}</color>" : "";
        }
    }
}
