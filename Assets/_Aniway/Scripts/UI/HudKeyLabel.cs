using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AniWay
{
    /// <summary>HUD 키 배지의 글자: 입력 설정(PlayerControls)에서 그 행동에 묶인 키를 읽어 보인다(F · SHIFT · Q).
    /// 키 이름을 글자로 박아 두지 않아서, 조작키를 바꾸면 배지도 저절로 바뀐다. 마우스 버튼이면 글자 대신 마우스 그림을 켠다.
    /// 키 이름은 바인딩 경로를 사람이 읽는 글자로 바꾼다(키보드 배열과 상관없어서 맥 한글 입력기에서도 'ㄹ'이 아니라 'F').</summary>
    public sealed class HudKeyLabel : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _controls;
        [Tooltip("행동 이름(맵/행동). 예: Player/EatFood, Player/Dash, Player/CycleSkill")]
        [SerializeField] private string _action = "Player/EatFood";
        [SerializeField] private TMP_Text _label;
        [Tooltip("마우스 버튼일 때 켜는 그림(비워 두면 마우스도 글자로)")]
        [SerializeField] private GameObject _mouseIcon;

        private string _shownPath;

        private void OnEnable() => Refresh(true);

        // 키를 바꾸면 경로가 달라진다 → 그때만 글자를 다시 쓴다
        private void LateUpdate() => Refresh(false);

        private void Refresh(bool force)
        {
            string path = BindingPath(_controls, _action);
            if (!force && path == _shownPath) return;
            _shownPath = path;
            bool mouse = UsesRightMouseIcon(path) && _mouseIcon != null;
            if (_mouseIcon != null) _mouseIcon.SetActive(mouse);
            _label.text = mouse ? "" : KeyName(path);
        }

        /// <summary>행동의 첫 번째 일반 바인딩 경로(WASD 같은 묶음 바인딩은 건너뛴다). 바꾼 키가 있으면 그 경로(effectivePath). 없으면 null.</summary>
        public static string BindingPath(InputActionAsset controls, string actionName)
        {
            InputAction action = controls != null ? controls.FindAction(actionName) : null;
            if (action == null) return null;
            foreach (InputBinding binding in action.bindings)
            {
                if (binding.isComposite || binding.isPartOfComposite) continue;
                string path = PlayerKeyBindings.PathFor(binding);
                if (!string.IsNullOrEmpty(path)) return path;
            }
            return null;
        }

        /// <summary>바인딩 경로 → 배지 글자(대문자). 예: &lt;Keyboard&gt;/space → SPACE, &lt;Keyboard&gt;/leftShift → SHIFT</summary>
        public static string KeyName(string path) => ShortName(path).ToUpperInvariant();

        /// <summary>바인딩 경로 → 화면 안내용 짧은 키 이름. 예: &lt;Keyboard&gt;/space → Space, &lt;Keyboard&gt;/leftShift → Shift.
        /// 'Left Shift'처럼 왼쪽·오른쪽이 붙은 키는 앞말을 뗀다(배지·안내 칸이 좁아서). 플레이어 쪽 안내 글자도 이것을 쓴다(PlayerInputReader.KeyName).</summary>
        public static string ShortName(string path)
        {
            switch (path)
            {
                case null: return "";
                case "<Mouse>/leftButton": return "LMB";
                case "<Mouse>/rightButton": return "RMB";
                case "<Mouse>/middleButton": return "MMB";
                case "<Mouse>/backButton": return "M4";
                case "<Mouse>/forwardButton": return "M5";
            }
            string name = InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
            if (name.StartsWith("Left ")) return name.Substring(5);
            if (name.StartsWith("Right ")) return name.Substring(6);
            return name;
        }

        public static bool UsesRightMouseIcon(string path) => path == "<Mouse>/rightButton";

        public static bool IsMouse(string path) => path != null && path.StartsWith("<Mouse>");
    }
}
