using System;
using UnityEngine;

namespace AniWay
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class StageLabExit : MonoBehaviour
    {
        [SerializeField] private BoxCollider2D _blocker;
        [SerializeField] private SpriteRenderer _marker;
        [SerializeField] private Sprite _openSprite;
        [SerializeField] private Sprite _closedSprite;
        [SerializeField] private bool _startsOpen;
        [SerializeField] private bool _hideOpenMarker;
        [SerializeField] private NavGrid _leftGrid;
        [SerializeField] private NavGrid _rightGrid;

        public bool IsOpen { get; private set; }
        public event Action<StageLabExit, Rigidbody2D> Approached;

        private void Awake() => ApplyOpenState(_startsOpen);

        public void SetOpen(bool open)
        {
            if (IsOpen == open)
            {
                SetMarker(open, open ? _openSprite : _closedSprite);
                return;
            }
            ApplyOpenState(open);
            // 한 문을 두 방이 공유하므로 양쪽 길찾기도 다시 읽습니다.
            if (_leftGrid != null) _leftGrid.Rebuild();
            if (_rightGrid != null) _rightGrid.Rebuild();
        }

        internal void ShowOpenMarker() => SetMarker(true, _openSprite);

        private void ApplyOpenState(bool open)
        {
            IsOpen = open;
            _blocker.enabled = !open;
            _marker.enabled = !open || !_hideOpenMarker;
            Sprite sprite = open ? _openSprite : _closedSprite;
            SetMarker(open, sprite);
        }

        private void SetMarker(bool open, Sprite sprite)
        {
            if (sprite != null)
            {
                _marker.sprite = sprite;
                _marker.color = Color.white;
            }
            else
            {
                _marker.color = open ? new Color(0.19f, 0.62f, 0.53f) : new Color(0.62f, 0.37f, 0.18f);
            }
        }

        // 보스 방 출구에 다가가면 보상이나 결과 화면을 시작합니다.
        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.CompareTag("Player")) Approached?.Invoke(this, other.attachedRigidbody);
        }
    }
}
