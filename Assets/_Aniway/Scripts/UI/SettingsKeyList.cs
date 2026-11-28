using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>기존 조작키 버튼에서 키를 받고 확인을 누를 때까지 변경 내용을 보관합니다.</summary>
    public class SettingsKeyList : MonoBehaviour
    {
        const string MouseLeftPath = "<Mouse>/leftButton";
        const string MouseRightPath = "<Mouse>/rightButton";
        const string CaptureMessage = "할당할 키 또는 마우스 버튼을 누르세요\nEsc로 취소";

        [Serializable]
        public class Row
        {
            public string Action;
            public string Part;
            public TMP_Text Key;
            public Image Mouse;
        }

        [SerializeField] InputActionAsset _controls;
        [SerializeField] Sprite _mouseLeft;
        [SerializeField] Sprite _mouseRight;
        [SerializeField] ScrollRect _scroll;
        [SerializeField] Row[] _rows;

        readonly Dictionary<Row, InputBinding> _bindings = new Dictionary<Row, InputBinding>();
        Dictionary<Guid, string> _draft;
        GameObject _capturePanel;
        TMP_Text _prompt;
        Row _waitingRow;
        int _listenFromFrame;
        EventSystem _eventSystem;
        bool _previousNavigation;

        void Awake()
        {
            foreach (Row row in _rows)
            {
                Image face = row.Key.transform.parent.GetComponent<Image>();
                if (!TryFindBinding(row, out InputBinding binding) || face == null) continue;
                _bindings.Add(row, binding);
                face.raycastTarget = true;
                row.Key.raycastTarget = false;
                row.Mouse.raycastTarget = false;
                row.Key.enableAutoSizing = true;
                row.Key.fontSizeMin = 17f;
                row.Key.fontSizeMax = row.Key.fontSize;
                Button button = face.GetComponent<Button>();
                if (button == null)
                {
                    button = face.gameObject.AddComponent<Button>();
                    button.targetGraphic = face;
                    button.navigation = new Navigation { mode = Navigation.Mode.None };
                    face.gameObject.AddComponent<MenuButton>();
                }
                button.onClick.AddListener(() => BeginCapture(row));
            }
        }

        void OnEnable() => Refresh();
        void OnDisable() => CancelCapture();

        internal void BeginEdit()
        {
            _draft = PlayerKeyBindings.BeginEdit();
            if (_scroll != null)
            {
                _scroll.StopMovement();
                _scroll.content.anchoredPosition = Vector2.zero;
            }
            Refresh();
        }

        internal void ResetToDefaults()
        {
            CancelCapture();
            _draft?.Clear();
            Refresh();
        }

        internal void CommitEdits()
        {
            if (_draft != null) PlayerKeyBindings.Commit(_draft);
        }

        internal void EndEdit()
        {
            CancelCapture();
            _draft = null;
        }

        void BeginCapture(Row row)
        {
            if (_draft == null || _waitingRow != null) return;
            if (_capturePanel == null) BuildCapturePanel();
            _waitingRow = row;
            // 버튼을 연 클릭은 할당에 사용하지 않습니다.
            _listenFromFrame = Time.frameCount + 1;
            _eventSystem = EventSystem.current;
            if (_eventSystem != null)
            {
                _previousNavigation = _eventSystem.sendNavigationEvents;
                _eventSystem.sendNavigationEvents = false;
                _eventSystem.SetSelectedGameObject(null);
            }
            _prompt.text = CaptureMessage;
            _capturePanel.SetActive(true);
        }

        internal bool CancelCapture()
        {
            if (_waitingRow == null) return false;
            _waitingRow = null;
            if (_capturePanel != null) _capturePanel.SetActive(false);
            if (_eventSystem != null) _eventSystem.sendNavigationEvents = _previousNavigation;
            _eventSystem = null;
            return true;
        }

        void LateUpdate()
        {
            if (_waitingRow == null || Time.frameCount < _listenFromFrame) return;
            string path = ReadPressedPath();
            if (path == null) return;
            if (IsReserved(path))
            {
                _prompt.text = "다른 기능에서 사용하는 키입니다.\n" + CaptureMessage;
                return;
            }

            InputBinding selected = _bindings[_waitingRow];
            string previous = EditPath(selected);
            // 다른 동작이 이미 쓰는 키면, 그 동작은 이 동작이 쓰던 키를 받습니다(두 동작의 키를 맞바꿈).
            foreach (InputBinding binding in _bindings.Values)
                if (binding.id != selected.id && string.Equals(EditPath(binding), path, StringComparison.OrdinalIgnoreCase))
                    SetDraft(binding, previous);
            SetDraft(selected, path);

            CancelCapture();
            Refresh();
        }

        // 기본 키와 같으면 바꾼 기록을 지우고, 다르면 새 키를 기록합니다.
        void SetDraft(InputBinding binding, string path)
        {
            if (string.Equals(binding.path, path, StringComparison.OrdinalIgnoreCase)) _draft.Remove(binding.id);
            else _draft[binding.id] = path;
        }

        static string ReadPressedPath()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
                foreach (KeyControl key in keyboard.allKeys)
                    if (key.keyCode != Key.Escape && key.wasPressedThisFrame) return "<Keyboard>/" + key.name;

            Mouse mouse = Mouse.current;
            if (mouse == null) return null;
            if (mouse.leftButton.wasPressedThisFrame) return MouseLeftPath;
            if (mouse.rightButton.wasPressedThisFrame) return MouseRightPath;
            if (mouse.middleButton.wasPressedThisFrame) return "<Mouse>/middleButton";
            if (mouse.backButton.wasPressedThisFrame) return "<Mouse>/backButton";
            if (mouse.forwardButton.wasPressedThisFrame) return "<Mouse>/forwardButton";
            return null;
        }

        bool IsReserved(string path) =>
            string.Equals(path, "<Keyboard>/f11", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(path, HudKeyLabel.BindingPath(_controls, "Player/PreviousSkill"), StringComparison.OrdinalIgnoreCase) ||
            string.Equals(path, HudKeyLabel.BindingPath(_controls, "Player/Summary"), StringComparison.OrdinalIgnoreCase);

        bool TryFindBinding(Row row, out InputBinding result)
        {
            InputAction action = _controls != null ? _controls.FindAction(row.Action) : null;
            bool wantPart = !string.IsNullOrEmpty(row.Part);
            if (action != null)
                foreach (InputBinding binding in action.bindings)
                {
                    if (binding.isComposite || binding.isPartOfComposite != wantPart ||
                        (wantPart && binding.name != row.Part)) continue;
                    result = binding;
                    return true;
                }
            result = default;
            return false;
        }

        string EditPath(InputBinding binding)
        {
            if (_draft == null) return PlayerKeyBindings.PathFor(binding);
            return _draft.TryGetValue(binding.id, out string path) ? path : binding.path;
        }

        void Refresh()
        {
            foreach (var item in _bindings)
            {
                Row row = item.Key;
                string path = EditPath(item.Value);
                Sprite mouse = path == MouseLeftPath ? _mouseLeft : path == MouseRightPath ? _mouseRight : null;
                row.Mouse.sprite = mouse;
                row.Mouse.enabled = mouse != null;
                row.Key.text = mouse != null ? "" : string.IsNullOrEmpty(path) ? "미지정" : KeyName(path);
            }
        }

        static string KeyName(string path) => path switch
        {
            MouseLeftPath => "좌클릭",
            MouseRightPath => "우클릭",
            "<Mouse>/middleButton" => "휠 클릭",
            "<Mouse>/backButton" => "마우스 뒤로",
            "<Mouse>/forwardButton" => "마우스 앞으로",
            _ => InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice),
        };

        void BuildCapturePanel()
        {
            // 입력을 기다리는 동안 같은 클릭이 설정창의 다른 버튼에도 전달되지 않게 가립니다.
            var window = GetComponentInParent<SettingsWindow>();
            Transform parent = window != null ? window.transform : transform;
            _capturePanel = new GameObject("Key Capture", typeof(RectTransform), typeof(Image));
            RectTransform backdrop = (RectTransform)_capturePanel.transform;
            backdrop.SetParent(parent, false);
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            _capturePanel.GetComponent<Image>().color = new Color(0.08f, 0.055f, 0.04f, 0.9f);

            var label = new GameObject("Prompt", typeof(RectTransform), typeof(TextMeshProUGUI));
            RectTransform rect = (RectTransform)label.transform;
            rect.SetParent(backdrop, false);
            rect.anchorMin = new Vector2(.1f, .35f);
            rect.anchorMax = new Vector2(.9f, .65f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _prompt = label.GetComponent<TMP_Text>();
            _prompt.font = _rows[0].Key.font;
            _prompt.fontSize = 32f;
            _prompt.alignment = TextAlignmentOptions.Center;
            _prompt.color = new Color(1f, .92f, .76f);
            _prompt.raycastTarget = false;
        }
    }
}
