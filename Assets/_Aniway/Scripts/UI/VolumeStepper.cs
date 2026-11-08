using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>설정 창 음량 한 줄의 보이는 부분: − 버튼, 값(80%), + 버튼. 버튼을 누르면 무엇을 할지는 SettingsWindow가 정한다.</summary>
    public class VolumeStepper : MonoBehaviour
    {
        [SerializeField] Button _minus;
        [SerializeField] Button _plus;
        [SerializeField] TMP_Text _value;

        public Button Minus => _minus;
        public Button Plus => _plus;

        // 0~1 → 0%~100%. 끝에 닿으면 그쪽 버튼은 누를 수 없게(어둡게) 한다
        public void Show(float volume)
        {
            _value.text = Mathf.RoundToInt(volume * 100f) + "%";
            _minus.interactable = volume > 0.001f;
            _plus.interactable = volume < 0.999f;
        }
    }
}
