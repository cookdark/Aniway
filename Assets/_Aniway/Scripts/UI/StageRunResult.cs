using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    public sealed class StageRunResult : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _title;
        [SerializeField] private Image _endingCard, _endingBackground;
        [SerializeField] private Sprite[] _endingCards, _endingBackgrounds;
        [SerializeField] private TMP_Text[] _records;
        [SerializeField] private StageHudProgress _progress;
        private PlayerFarewellController _farewell;
        private StageHudParty _partyHud;
        private RectTransform _farewellPanel;
        private int _killed, _purified;
        private bool _open;
        private float _previousTimeScale;

        internal float? ElapsedSeconds => _progress != null ? _progress.ElapsedSeconds : null;
        internal int Killed => _killed;
        internal int Purified => _purified;

        private void Awake()
        {
            _farewell = _input.GetComponent<PlayerFarewellController>();
            _partyHud = FindFirstObjectByType<StageHudParty>(FindObjectsInactive.Include);
            _title.onClick.AddListener(() => SceneFader.Load("Title"));
        }

        private void OnEnable() => EnemyHealth.AnyResolved += RecordEnemy;

        private void RecordEnemy(EnemyHealth enemy, bool purified)
        {
            if (_open || enemy.gameObject.scene != gameObject.scene) return;
            if (purified) _purified++;
            else _killed++;
        }

        internal void Open(int seeds)
        {
            if (_open) return;
            _open = true;
            _previousTimeScale = Time.timeScale;
            _input.SetGameplayBlocked(this, true);
            Time.timeScale = 0f;
            // 결과 화면을 밑에 켜 두고 그 위에 씨앗 수에 맞는 엔딩 영상을 튼다 → 영상이 옅어지면 결과 화면이 드러난다
            SceneFader.Switch(() => { ShowResult(seeds); CutscenePlayer.Play(CutsceneData.EndingFor(seeds), null); });
        }

        private void ShowResult(int seeds)
        {
            int ending = seeds == 0 ? 0 : seeds == 3 ? 2 : 1;
            if (_endingCard != null)
            {
                _endingCard.sprite = _endingCards[ending];
                _endingBackground.sprite = _endingBackgrounds[ending];
                _endingBackground.enabled = _endingBackground.sprite != null;
                if (_endingBackground.enabled && _endingBackground.TryGetComponent(out AspectRatioFitter fitter))
                    fitter.aspectRatio = _endingBackground.sprite.rect.width / _endingBackground.sprite.rect.height;
                int consumed = 0, returned = 0;
                if (_farewell != null)
                    foreach (var entry in _farewell.History)
                    {
                        if (entry.Method == PlayerAnimalStatus.Consumed) consumed++;
                        if (entry.Method == PlayerAnimalStatus.Returned) returned++;
                    }
                int seconds = Mathf.FloorToInt(ElapsedSeconds ?? 0f);
                _records[0].text = consumed.ToString();
                _records[1].text = returned.ToString();
                _records[2].text = $"{seconds / 60:00}:{seconds % 60:00}";
                _records[3].text = _killed.ToString();
                _records[4].text = _purified.ToString();
            }
            ShowFarewellPanel();
            _panel.SetActive(true);
        }

        private void ShowFarewellPanel()
        {
            if (_endingCard == null) return;
            RectTransform card = _endingCard.rectTransform;
            card.anchorMin = card.anchorMax = card.pivot = Vector2.one * .5f;
            card.anchoredPosition = Vector2.zero;
            if (_farewellPanel != null)
            {
                _farewellPanel.gameObject.SetActive(false);
                Destroy(_farewellPanel.gameObject);
                _farewellPanel = null;
            }
            if (_partyHud == null || _farewell == null || _farewell.History.Count == 0) return;

            const float width = 318f;
            const float rowHeight = 185f;
            var panel = AddImage(card, "Farewell portraits", new Color(.085f, .060f, .056f, .98f),
                new Vector2(width, 84f + _farewell.History.Count * rowHeight), Vector2.zero);
            _farewellPanel = panel.rectTransform;
            _farewellPanel.anchorMin = _farewellPanel.anchorMax = new Vector2(1f, .5f);
            _farewellPanel.pivot = new Vector2(0f, .5f);
            _farewellPanel.anchoredPosition = new Vector2(24f, 0f);
            panel.sprite = Resources.Load<Sprite>("FarewellResultFrame");
            if (panel.sprite != null)
            {
                panel.color = Color.white;
                panel.type = Image.Type.Sliced;
            }
            FitFarewellPanel();
            AddText(_farewellPanel, "함께했던 동물", 30f, new Color(1f, .87f, .64f),
                new Vector2(290f, 44f), new Vector2(0f, _farewellPanel.sizeDelta.y * .5f - 34f));

            int index = 0;
            foreach (PlayerFarewellRecord entry in _farewell.History)
            {
                AnimalCardData data = _partyHud.CardById(entry.AnimalId);
                bool returned = entry.Method == PlayerAnimalStatus.Returned;
                Color accent = returned ? new Color(.57f, .89f, .72f) : new Color(1f, .64f, .50f);
                float y = _farewellPanel.sizeDelta.y * .5f - 66f - rowHeight * (index++ + .5f);
                var row = AddImage(_farewellPanel, "Farewell entry", new Color(.14f, .099f, .09f),
                    new Vector2(282f, 164f), new Vector2(0f, y)).rectTransform;
                AddImage(row, "Method accent", accent, new Vector2(3f, 136f), new Vector2(-132f, 0f));
                Sprite portrait = data != null ? data.Portrait ?? data.SelectionPortrait : null;
                if (portrait != null) AddFace(row, entry.AnimalId, portrait, accent);

                string name = data != null && data.Animal != null ? data.Animal.DisplayName : entry.AnimalId;
                AddText(row, name, 25f, new Color(1f, .95f, .84f),
                    new Vector2(130f, 39f), new Vector2(72f, 19f));
                AddText(row, returned ? "귀향" : "포식", 23f, accent,
                    new Vector2(130f, 35f), new Vector2(72f, -21f));
            }
        }

        private void LateUpdate()
        {
            if (_open && _farewellPanel != null) FitFarewellPanel();
        }

        private void FitFarewellPanel()
        {
            RectTransform card = _endingCard.rectTransform;
            if (!(card.parent is RectTransform overlay)) return;
            float maxRight = overlay.rect.width * .5f - 12f;
            float space = maxRight - card.rect.width * .5f - 24f;
            _farewellPanel.localScale = Vector3.one * Mathf.Clamp01(space / _farewellPanel.rect.width);
        }

        private static void AddFace(RectTransform row, string animalId, Sprite portrait, Color accent)
        {
            var border = AddImage(row, "Portrait frame", Color.Lerp(new Color(.48f, .30f, .20f), accent, .48f),
                new Vector2(126f, 126f), new Vector2(-62f, 0f)).rectTransform;
            var window = AddImage(border, "Portrait crop", new Color(.10f, .071f, .075f),
                new Vector2(120f, 120f), Vector2.zero).rectTransform;
            window.gameObject.AddComponent<RectMask2D>();

            // Center the crop on the face, in pixels from the top-left of each HUD portrait.
            var focus = animalId.ToLowerInvariant() switch
            {
                "cobra" => new Vector3(28f, 15f, 33f),
                "fox" => new Vector3(35f, 16f, 34f),
                "platypus" => new Vector3(35f, 32f, 30f),
                "rhino" => new Vector3(39f, 21f, 34f),
                "roadrunner" => new Vector3(33f, 16f, 34f),
                "turtle" => new Vector3(40f, 23f, 30f),
                _ => new Vector3(portrait.rect.width * .5f, portrait.rect.height * .5f, portrait.rect.height)
            };
            Vector2 size = portrait.rect.size;
            float scale = window.rect.width / focus.z;
            Vector2 offset = new Vector2(size.x * .5f - focus.x, focus.y - size.y * .5f) * scale;
            Image face = AddImage(window, "Animal face", Color.white, size * scale, offset);
            face.sprite = portrait;
            face.preserveAspect = true;
        }

        private static Image AddImage(RectTransform parent, string name, Color color, Vector2 size, Vector2 at)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            Place(image.rectTransform, parent, size, at);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void AddText(RectTransform parent, string content, float fontSize, Color color, Vector2 size, Vector2 at)
        {
            var text = new GameObject(content, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            Place(text.rectTransform, parent, size, at);
            text.font = _records[0].font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontSizeMin = 17f;
            text.fontSizeMax = fontSize;
            text.enableAutoSizing = true;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
        }

        private static void Place(RectTransform rect, RectTransform parent, Vector2 size, Vector2 at)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = size;
            rect.anchoredPosition = at;
        }

        private void OnDisable()
        {
            EnemyHealth.AnyResolved -= RecordEnemy;
            if (!_open) return;
            _open = false;
            if (Time.timeScale == 0f) Time.timeScale = _previousTimeScale;
            if (_input != null) _input.SetGameplayBlocked(this, false);
        }
    }
}
