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
        private bool _open;

        private void Awake()
        {
            _retry.onClick.AddListener(() => SceneFader.Load(gameObject.scene.name));
            _title.onClick.AddListener(() => SceneFader.Load("Title"));
        }

        internal void Open(string animal, int seeds)
        {
            _open = true;
            _heading.text = seeds == 0 ? "새로 지은 집" : seeds == 3 ? "되찾은 집" : "함께 사는 집";
            _detail.text = $"{animal} 귀향\n정화의 씨앗 {seeds} / 3";
            _input.SetGameplayBlocked(this, true);
            Time.timeScale = 0f;
            _panel.SetActive(true);
        }

        private void OnDisable()
        {
            if (!_open) return;
            _open = false;
            if (Time.timeScale == 0f) Time.timeScale = 1f;
            if (_input != null) _input.SetGameplayBlocked(this, false);
        }
    }
}
