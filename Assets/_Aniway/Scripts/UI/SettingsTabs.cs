using UnityEngine;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>설정 창 위쪽 탭(소리·화면·조작키). 누른 탭의 내용 판 하나만 켜고, 그 탭은 '고른 모양'(금색 그림)을 켠다.
    /// 고른 모양이 평소 그림을 덮어 쓰므로, 고른 동안에는 평소 그림을 숨긴다(가장자리가 겹쳐 보이지 않게).</summary>
    public class SettingsTabs : MonoBehaviour
    {
        [Tooltip("탭 버튼·고른 모양·내용 판은 같은 순서")]
        [SerializeField] Button[] _tabs;
        [Tooltip("고른 탭에서만 켜는 금색 그림(탭 버튼의 자식)")]
        [SerializeField] GameObject[] _selectedLooks;
        [SerializeField] GameObject[] _pages;

        void Awake()
        {
            for (int i = 0; i < _tabs.Length; i++)
            {
                int index = i;   // 람다가 바뀌는 i 대신 이 탭의 번호를 기억하게
                _tabs[i].onClick.AddListener(() => Show(index));
            }
        }

        public void Show(int index)
        {
            for (int i = 0; i < _tabs.Length; i++)
            {
                bool chosen = i == index;
                _pages[i].SetActive(chosen);
                _selectedLooks[i].SetActive(chosen);
                _tabs[i].targetGraphic.enabled = !chosen;
            }
        }
    }
}
