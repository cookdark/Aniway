using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>켜고 끄는 버튼 하나(전체 화면·플레이 시간 표시). 켜짐·꺼짐 그림(toggle_on·toggle_off)과 글자(on·off)를 바꿔 보인다.
    /// 그림이 없으면 바탕색(금색·회색)으로 구분한다. 누르면 무엇을 할지는 SettingsWindow가 정한다.</summary>
    [RequireComponent(typeof(Button))]
    public class OnOffButton : MonoBehaviour
    {
        [SerializeField] Image _face;
        [SerializeField] TMP_Text _label;
        [SerializeField] Sprite _onSprite;
        [SerializeField] Sprite _offSprite;
        [Tooltip("그림이 없을 때 바탕색")]
        [SerializeField] Color _onColor = new Color(0.55f, 0.38f, 0.12f);
        [SerializeField] Color _offColor = new Color(0.25f, 0.25f, 0.27f);
        [SerializeField] string _onText = "on";
        [SerializeField] string _offText = "off";

        public Button Button => GetComponent<Button>();

        public void Show(bool on)
        {
            Sprite sprite = on ? _onSprite : _offSprite;
            _face.sprite = sprite;
            _face.color = sprite != null ? Color.white : on ? _onColor : _offColor;
            _label.text = on ? _onText : _offText;
        }
    }
}
