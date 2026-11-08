using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AniWay
{
    /// <summary>조작키 탭: 입력 설정(PlayerControls)에서 행동마다 지금 키를 읽어 보여 준다. 지금은 보기만 한다(키 바꾸기는 아직 없다).
    /// 키 이름은 바인딩 경로(&lt;Keyboard&gt;/r)를 장치 이름 없이 사람이 읽는 글자(R)로 바꾼 것 → 맥 입력기가 한글이어도 'ㄱ'이 아니라 R.
    /// 마우스 왼쪽·오른쪽 버튼은 글자 대신 마우스 그림을 보인다(그림이 없으면 '좌클릭'·'우클릭').</summary>
    public class SettingsKeyList : MonoBehaviour
    {
        const string MouseLeftPath = "<Mouse>/leftButton";
        const string MouseRightPath = "<Mouse>/rightButton";

        [Serializable]
        public class Row
        {
            [Tooltip("행동 이름(예: Player/Dash)")]
            public string Action;
            [Tooltip("이동처럼 키 여러 개를 묶은 행동이면 그중 하나(up·down·left·right). 아니면 비운다")]
            public string Part;
            public TMP_Text Key;
            public Image Mouse;
        }

        [SerializeField] InputActionAsset _controls;
        [SerializeField] Sprite _mouseLeft;
        [SerializeField] Sprite _mouseRight;
        [SerializeField] Row[] _rows;

        // 탭을 열 때마다 읽는다
        void OnEnable()
        {
            foreach (Row row in _rows) Show(row, FindPath(row));
        }

        string FindPath(Row row)
        {
            InputAction action = _controls != null ? _controls.FindAction(row.Action) : null;
            if (action == null) return null;
            bool wantPart = !string.IsNullOrEmpty(row.Part);
            foreach (InputBinding binding in action.bindings)
            {
                if (binding.isComposite) continue;   // 묶음 머리(WASD) 자체는 키가 아니다
                bool match = wantPart ? binding.isPartOfComposite && binding.name == row.Part : !binding.isPartOfComposite;
                if (match) return binding.effectivePath;
            }
            return null;
        }

        void Show(Row row, string path)
        {
            Sprite mouse = path == MouseLeftPath ? _mouseLeft : path == MouseRightPath ? _mouseRight : null;
            row.Mouse.sprite = mouse;
            row.Mouse.enabled = mouse != null;
            row.Key.text = mouse != null ? "" : KeyName(path);
        }

        static string KeyName(string path)
        {
            if (string.IsNullOrEmpty(path)) return "?";
            if (path == MouseLeftPath) return "좌클릭";
            if (path == MouseRightPath) return "우클릭";
            return InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }
    }
}
