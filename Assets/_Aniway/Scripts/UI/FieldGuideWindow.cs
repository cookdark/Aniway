using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    internal sealed partial class FieldGuideWindow : MonoBehaviour
    {
        private static readonly Color Cream = new Color32(250, 232, 208, 255);
        private static readonly Color Soft = new Color32(218, 193, 169, 255);
        private static readonly Color Gold = new Color32(255, 210, 138, 255);
        private static readonly Color Purple = new Color32(232, 177, 242, 255);
        private static readonly Color Mint = new Color32(171, 233, 201, 255);
        private static readonly Color Bronze = new Color32(111, 75, 52, 255);
        private static readonly Color Shade = new Color32(31, 21, 21, 255);

        private enum Page { Run, Enemies, Bosses, Animals, Terrain, Combat }
        private FieldGuideAssets _art;
        private GameObject _player;
        private RectTransform _canvasBox, _viewport, _body;
        private Button[] _tabs;
        private TMP_Text[] _tabLabels;
        private Image[] _tabMarks;
        private Page _page;
        private int _enemy, _animal, _terrain;
        private bool _elite;
        private PlayerInputReader _blockedInput;
        private float? _gameplayTimeScale;

        internal bool IsOpen => gameObject.activeSelf;

        internal static FieldGuideWindow Install(RectTransform parent, Vector2 anchor, Vector2 position, float size, GameObject player = null)
        {
            FieldGuideAssets art = FieldGuideAssets.Load();
            if (art == null) return null;
            Canvas canvas = parent.GetComponentInParent<Canvas>(true)?.rootCanvas;
            if (canvas == null) return null;

            RectTransform container = Box(canvas.transform, "FieldGuide", default);
            container.gameObject.SetActive(false);
            container.anchorMin = Vector2.zero;
            container.anchorMax = Vector2.one;
            container.offsetMin = container.offsetMax = Vector2.zero;
            var guide = container.gameObject.AddComponent<FieldGuideWindow>();
            guide._canvasBox = container;
            guide._art = art;
            guide._player = player;

            RectTransform launcher = Box(parent, "Help", new Rect(0, 0, size, size));
            launcher.anchorMin = launcher.anchorMax = anchor;
            launcher.pivot = new Vector2(.5f, .5f);
            launcher.anchoredPosition = position;
            var face = launcher.gameObject.AddComponent<Image>();
            face.sprite = art.Menu.SmallButton;
            Art(launcher, "Question Mark", new Rect(size * .18f, size * .17f, size * .64f, size * .66f), art.Image("Help"), true);
            var button = launcher.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.colors = new ColorBlock
            {
                normalColor = Color.white, highlightedColor = Gold, pressedColor = new Color32(190, 134, 79, 255),
                selectedColor = Gold, disabledColor = Color.gray, colorMultiplier = 1f, fadeDuration = .08f
            };
            var tooltip = guide.Tooltip(launcher, parent, "도움말", 102f, 38f);
            button.onClick.AddListener(() =>
            {
                if (SceneFader.IsBusy) return;
                ClickSound.Play();
                tooltip.Hide();
                guide.Open();
            });
            return guide;
        }

        internal void Open(bool pauseGameplay = false)
        {
            if (IsOpen) return;
            if (_viewport == null) Build();
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            Resize();
            EventSystem.current?.SetSelectedGameObject(null);
            Show(Page.Run);

            if (pauseGameplay)
            {
                _gameplayTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                _blockedInput = _player.GetComponent<PlayerInputReader>();
                if (_blockedInput != null) _blockedInput.SetGameplayBlocked(this, true);
            }
        }

        internal void Close()
        {
            if (!IsOpen) return;
            EventSystem.current?.SetSelectedGameObject(null);
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (_blockedInput != null) _blockedInput.SetGameplayBlocked(this, false);
            _blockedInput = null;
            if (_gameplayTimeScale.HasValue && Time.timeScale == 0f) Time.timeScale = _gameplayTimeScale.Value;
            _gameplayTimeScale = null;
        }

        private void Update()
        {
            // 게임 안에서는 PauseMenu가 같은 ESC 입력을 받아 도감만 닫는다.
            if (_player == null && Keyboard.current?.escapeKey.wasPressedThisFrame == true) Close();
        }

        private void OnRectTransformDimensionsChange() => Resize();

        private void Resize()
        {
            if (_viewport == null) return;
            Rect canvas = _canvasBox.rect;
            float scale = Mathf.Min(canvas.width / 1920f, canvas.height / 1080f);
            _viewport.localScale = Vector3.one * scale;
        }

        private void Build()
        {
            var dim = _canvasBox.gameObject.AddComponent<Image>();
            dim.color = new Color(0, 0, 0, .88f);
            _viewport = Box(_canvasBox, "1920x1080 Layout", new Rect(0, 0, 1920, 1080));
            _viewport.anchorMin = _viewport.anchorMax = _viewport.pivot = new Vector2(.5f, .5f);
            _viewport.anchoredPosition = Vector2.zero;
            Art(_viewport, "Frame", new Rect(92, 47, 1736, 982), _art.Image("Window"));
            Label(_viewport, "현장 도감", new Rect(766, 72, 388, 63), 44, Gold, TextAlignmentOptions.Center);
            Button close = Press(_viewport, "Close", new Rect(1700, 107, 52, 47), _art.Menu.SmallButton, _art.Image("RowHover"), Close);
            Label(close.transform, "×", new Rect(0, 0, 52, 47), 38, Cream, TextAlignmentOptions.Center);

            string[] labels = FieldGuideEntries.Tabs;
            _tabs = new Button[labels.Length];
            _tabLabels = new TMP_Text[labels.Length];
            _tabMarks = new Image[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                Page destination = (Page)i;
                Button tab = Press(_viewport, labels[i], new Rect(147 + i * 273, 164, 260, 62), _art.Menu.ButtonNormal,
                    _art.Menu.ButtonHover, () => Show(destination), _art.Menu.ButtonPressed);
                _tabs[i] = tab;
                RectTransform caption = Box(tab.transform, "Caption", new Rect(20, 0, 220, 60));
                var layout = caption.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.spacing = 10;
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = layout.childForceExpandHeight = false;
                var icon = Art(caption, "Tab Icon", new Rect(0, 0, 28, 28), _art.Illustration("TabIcons", i, labels.Length), true);
                var iconSize = icon.gameObject.AddComponent<LayoutElement>();
                iconSize.minWidth = iconSize.preferredWidth = iconSize.minHeight = iconSize.preferredHeight = 28;
                _tabLabels[i] = Label(caption, labels[i], new Rect(0, 0, 220, 60), 32, Cream, TextAlignmentOptions.Center);
                _tabMarks[i] = Art(tab.transform, "Current tab", new Rect(107, 56, 46, 2), null, tint: Gold);
            }
        }

        private void Show(Page page)
        {
            _page = page;
            for (int i = 0; i < _tabs.Length; i++)
            {
                bool selected = i == (int)page;
                _tabs[i].image.sprite = selected ? _art.Menu.ButtonHover : _art.Menu.ButtonNormal;
                _tabLabels[i].color = selected ? Gold : Cream;
                _tabMarks[i].enabled = selected;
            }
            DrawPage();
        }

        private void DrawPage()
        {
            if (_body != null)
            {
                _body.gameObject.SetActive(false);
                Destroy(_body.gameObject);
            }
            _body = Box(_viewport, _page.ToString(), new Rect(0, 0, 1920, 1080));
            switch (_page)
            {
                case Page.Run: DrawRun(); break;
                case Page.Enemies: DrawEnemies(); break;
                case Page.Bosses: DrawBosses(); break;
                case Page.Animals: DrawAnimals(); break;
                case Page.Terrain: DrawTerrain(); break;
                case Page.Combat: DrawCombat(); break;
            }
        }

        private static RectTransform Box(Transform parent, string name, Rect area)
        {
            var box = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0, 1);
            box.anchoredPosition = new Vector2(area.x, -area.y);
            box.sizeDelta = area.size;
            return box;
        }

        private static Image Art(Transform parent, string name, Rect area, Sprite sprite,
            bool preserveAspect = false, bool sliced = false, Color? tint = null)
        {
            var image = Box(parent, name, area).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = preserveAspect;
            image.color = tint ?? Color.white;
            image.enabled = sprite != null || tint.HasValue;
            image.raycastTarget = false;
            return image;
        }

        private static void CroppedArt(Transform parent, string name, Rect area, Sprite sprite, Rect crop)
        {
            Rect source = sprite.rect;
            Texture2D texture = sprite.texture;
            var image = Box(parent, name, area).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.texture = texture;
            image.uvRect = new Rect((source.x + crop.x * source.width) / texture.width,
                (source.y + crop.y * source.height) / texture.height,
                crop.width * source.width / texture.width, crop.height * source.height / texture.height);
        }

        private TMP_Text Label(Transform parent, string text, Rect area, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft, bool bold = true)
        {
            var label = Box(parent, text.Length == 0 ? "Value" : text, area).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = _art.Font;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.text = text;
            label.color = color;
            label.alignment = alignment;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
            return label;
        }

        private Button Press(Transform parent, string name, Rect area, Sprite normal, Sprite hover, Action action,
            Sprite pressed = null, bool sliced = false)
        {
            Image face = Art(parent, name, area, normal, sliced: sliced);
            face.raycastTarget = true;
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { highlightedSprite = hover, pressedSprite = pressed ?? hover };
            button.onClick.AddListener(() => { ClickSound.Play(); action(); });
            return button;
        }

        private FieldGuideTooltip Tooltip(RectTransform owner, Transform layer, string value, float width, float height, bool above = false)
        {
            Rect ownerRect = owner.rect;
            var box = Plate(layer, "Tooltip", new Rect(0, 0, width, height));
            var rect = box.rectTransform;
            if (above)
            {
                rect.pivot = new Vector2(.5f, 0f);
                rect.anchoredPosition = owner.anchoredPosition + new Vector2(ownerRect.width * .5f, 8f);
            }
            else
            {
                rect.anchorMin = rect.anchorMax = owner.anchorMin;
                rect.pivot = new Vector2(1f, .5f);
                rect.anchoredPosition = owner.anchoredPosition - new Vector2(ownerRect.width * .5f + 8f, 0f);
            }
            Label(rect, value, new Rect(8, 3, width - 16, height - 6), 22, Cream, TextAlignmentOptions.Center, false);
            var tip = owner.gameObject.AddComponent<FieldGuideTooltip>();
            tip.Connect(box.gameObject);
            return tip;
        }

        private Image Plate(Transform parent, string name, Rect area) => Art(parent, name, area, _art.Image("Plate"), sliced: true);
        private void Rule(Transform parent, float x, float y, float width) => Art(parent, "Divider", new Rect(x, y, width, 1.5f), null, tint: Bronze);
        private void Panel(Rect area) => Art(_body, "Gold Panel", area, _art.Menu.CardNormal, sliced: true);

        private void Split()
        {
            Panel(new Rect(147, 249, 399, 718));
            Panel(new Rect(568, 249, 1205, 718));
        }

        private void Banner(Rect area, Sprite sprite)
        {
            Plate(_body, "Illustration Border", area);
            area.x += 2; area.y += 2; area.width -= 4; area.height -= 4;
            Art(_body, "Illustration", area, sprite);
        }

        private void Pill(string text, float x, float y, float width, Color color, Sprite icon = null)
        {
            var plate = Plate(_body, "Badge", new Rect(x, y, width, 43));
            if (icon != null) Art(plate.transform, "Icon", new Rect(10, 9, 26, 25), icon, true);
            Label(plate.transform, text, new Rect(icon != null ? 31 : 3, 0, width - (icon != null ? 37 : 6), 43), 26,
                color, TextAlignmentOptions.Center);
        }

        private void Heading(string title, string badge, Color color, float badgeWidth, Sprite icon = null)
        {
            TMP_Text name = Label(_body, title, new Rect(608, 273, 1090, 67), 54, Cream);
            Pill(badge, 633 + name.GetPreferredValues(title).x, 287, badgeWidth, color, icon);
        }

        private void ChooseRow(string title, string detail, Sprite icon, Rect rect, bool selected, Action action)
        {
            Button row = Press(_body, title, rect, _art.Image(selected ? "RowSelected" : "Row"), _art.Image("RowHover"), action, sliced: true);
            Art(row.transform, "Portrait", new Rect(13, 8, 78, rect.height - 16), icon, true);
            Label(row.transform, title, new Rect(109, detail == null ? 0 : 11, rect.width - 129, detail == null ? rect.height : 50),
                30, selected ? Gold : Cream);
            if (detail != null) Label(row.transform, detail, new Rect(109, 59, rect.width - 129, 36), 23, Soft, bold: false);
            if (selected)
            {
                Image mark = Art(row.transform, "Selected", new Rect(rect.width - 20, rect.height * .5f - 3, 6, 6), null, tint: Gold);
                mark.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            }
        }

        private static Sprite Portrait(AnimalCardData card, bool corrupted = false) => card == null ? null : corrupted
            ? (card.CorruptedPortrait != null ? card.CorruptedPortrait : card.Portrait)
            : (card.SelectionPortrait != null ? card.SelectionPortrait : card.Portrait);
    }
}
