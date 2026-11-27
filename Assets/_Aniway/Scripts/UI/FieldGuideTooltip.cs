using UnityEngine;
using UnityEngine.EventSystems;

namespace AniWay
{
    internal sealed class FieldGuideTooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private GameObject _box;

        internal void Connect(GameObject box)
        {
            _box = box;
            Hide();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _box.transform.SetAsLastSibling();
            _box.SetActive(true);
        }

        public void OnPointerExit(PointerEventData eventData) => Hide();
        private void OnDisable() => Hide();
        internal void Hide()
        {
            if (_box != null) _box.SetActive(false);
        }
    }
}
