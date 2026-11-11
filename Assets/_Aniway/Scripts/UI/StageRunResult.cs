using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    public sealed class StageRunResult : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _heading, _detail;
        [SerializeField] private Button _retry, _title;
        [SerializeField] private Image _endingCard, _endingBackground;
        [SerializeField] private Sprite[] _endingCards, _endingBackgrounds;
        [SerializeField] private TMP_Text[] _records;
        [SerializeField] private StageHudProgress _progress;
        private PlayerFarewellController _farewell;
        private int _killed, _purified;
        private bool _open;

        private void Awake()
        {
            _farewell = _input.GetComponent<PlayerFarewellController>();
            _retry.onClick.AddListener(() => SceneFader.Load(gameObject.scene.name));
            _title.onClick.AddListener(() => SceneFader.Load("Title"));
        }

        private void OnEnable() => EnemyHealth.AnyResolved += RecordEnemy;

        private void RecordEnemy(EnemyHealth enemy, bool purified)
        {
            if (_open || enemy.gameObject.scene != gameObject.scene) return;
            if (purified) _purified++;
            else _killed++;
        }

        internal void Open(string animal, int seeds)
        {
            _open = true;
            _heading.text = seeds == 0 ? "새로 지은 집" : seeds == 3 ? "되찾은 집" : "함께 사는 집";
            _detail.text = $"{animal} 귀향\n정화의 씨앗 {seeds} / 3";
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
                int seconds = _progress != null ? Mathf.FloorToInt(_progress.ElapsedSeconds) : 0;
                _records[0].text = consumed.ToString();
                _records[1].text = returned.ToString();
                _records[2].text = $"{seconds / 60:00}:{seconds % 60:00}";
                _records[3].text = _killed.ToString();
                _records[4].text = _purified.ToString();
            }
            _input.SetGameplayBlocked(this, true);
            Time.timeScale = 0f;
            _panel.SetActive(true);
        }

        private void OnDisable()
        {
            EnemyHealth.AnyResolved -= RecordEnemy;
            if (!_open) return;
            _open = false;
            if (Time.timeScale == 0f) Time.timeScale = 1f;
            if (_input != null) _input.SetGameplayBlocked(this, false);
        }
    }
}
