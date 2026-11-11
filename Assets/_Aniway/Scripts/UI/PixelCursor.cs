using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class PixelCursor : MonoBehaviour
    {
        [SerializeField] private Texture2D _normal, _pressed;
        [SerializeField] private Vector2 _hotspot = new Vector2(1f, 2f);
        private Texture2D _shown;

        private void LateUpdate()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            bool held = mouse.leftButton.isPressed || mouse.rightButton.isPressed;
            Texture2D art = held && _pressed != null ? _pressed : _normal;
            if (art == _shown) return;
            Cursor.SetCursor(art, _hotspot, CursorMode.Auto);
            _shown = art;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) _shown = null;
        }

        private void OnDisable()
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            _shown = null;
        }
    }
}
