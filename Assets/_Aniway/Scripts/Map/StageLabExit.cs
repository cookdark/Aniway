using System;
using System.Collections.Generic;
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

        [SerializeField] private bool _linkPassage;

        private StageLabExit _passageOwner;
        private readonly List<StageLabExit> _passageDoors = new List<StageLabExit>();
        private readonly List<SpriteRenderer> _passageMarkers = new List<SpriteRenderer>();
        private readonly List<Collider2D> _passageBlockers = new List<Collider2D>();
        public bool IsOpen { get; private set; }
        internal NavGrid ApproachGrid => _leftGrid;
        internal Vector2 GuideAnchor => (Vector2)transform.position - Vector2.right * 0.9f;
        internal Vector2 FarewellDoorPosition => _marker != null ? _marker.transform.position : transform.position;
        // Use the closed artwork so opening/hiding the door cannot move the camera limit.
        public float CameraRightEdge
        {
            get
            {
                if (_marker == null) return transform.position.x;
                if (_closedSprite == null) return _marker.bounds.max.x;
                Bounds bounds = _closedSprite.bounds;
                float right = float.NegativeInfinity;
                for (int x = 0; x < 2; x++)
                    for (int y = 0; y < 2; y++)
                        right = Mathf.Max(right, _marker.transform.TransformPoint(new Vector3(
                            x == 0 ? bounds.min.x : bounds.max.x,
                            y == 0 ? bounds.min.y : bounds.max.y, 0f)).x);
                return right;
            }
        }
        public event Action<StageLabExit, Rigidbody2D> Approached;

        internal bool Overlaps(Rect area)
        {
            // 열린 문도 자리를 차지하므로 꺼진 콜라이더의 설정 크기를 읽습니다.
            return OverlapsBox(area, _blocker) || OverlapsBox(area, GetComponent<BoxCollider2D>());
        }

        private static bool OverlapsBox(Rect area, BoxCollider2D box)
        {
            if (box == null) return false;
            Vector2 center = box.transform.TransformPoint(box.offset);
            Vector2 horizontal = box.transform.TransformVector(box.size.x * 0.5f, 0f, 0f);
            Vector2 vertical = box.transform.TransformVector(0f, box.size.y * 0.5f, 0f);
            Vector2 extent = new(Mathf.Abs(horizontal.x) + Mathf.Abs(vertical.x),
                Mathf.Abs(horizontal.y) + Mathf.Abs(vertical.y));
            return area.Overlaps(new Rect(center - extent, extent * 2f));
        }

        private void Awake() => ApplyOpenState(_startsOpen);

        private void Start()
        {
            if (!_linkPassage) return;
            FindPassage();
            // The room's original exit owns the initial state, regardless of clone Awake order.
            _passageOwner.ApplyPassageState(_passageOwner.IsOpen, false);
        }

        private void FindPassage()
        {
            if (_passageOwner != null) return;
            _passageOwner = this;
            if (!_linkPassage) return;
            var rooms = FindObjectsByType<StageLabRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            StageLabRoom room = null;
            float nearest = float.PositiveInfinity;
            // A second gate may be parented to the next room's entrance.
            // Choose the passage's original exit by position, not hierarchy.
            foreach (var candidate in rooms)
            {
                if (candidate.gameObject.scene != gameObject.scene || candidate.Exit == null) continue;
                float distance = Mathf.Abs(candidate.Exit.transform.position.x - transform.position.x);
                if (Mathf.Abs(candidate.Exit.transform.position.y - transform.position.y) > 0.75f || distance >= nearest) continue;
                room = candidate;
                nearest = distance;
            }
            if (room == null) return;
            float left = room.Center.x +
                (room.Center.x - room.transform.position.x);
            float right = float.PositiveInfinity;
            foreach (var next in rooms)
            {
                if (next.gameObject.scene != gameObject.scene || next.transform.position.x <= room.transform.position.x) continue;
                if (next.transform.position.x < right) right = next.transform.position.x;
            }
            if (float.IsPositiveInfinity(right)) right = left + 1f;
            float y = transform.position.y;
            bool InPassage(Transform item) => item.gameObject.scene == gameObject.scene &&
                item.position.x >= left - 1f && item.position.x <= right + 1f &&
                Mathf.Abs(item.position.y - y) <= 0.75f;
            _passageOwner = room.Exit != null ? room.Exit : this;
            foreach (var door in FindObjectsByType<StageLabExit>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (door._linkPassage && InPassage(door.transform)) _passageDoors.Add(door);
            foreach (var marker in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!InPassage(marker.transform)) continue;
                // Unity duplicates retain the Exit_Door name prefix. Sprite matching also
                // accepts renamed copies without treating nearby props as doors.
                if (!marker.name.StartsWith("Exit_Door") && marker != _marker &&
                    (marker.sprite == null || (marker.sprite != _openSprite && marker.sprite != _closedSprite))) continue;
                var blocker = marker.GetComponent<BoxCollider2D>();
                if (blocker == null || blocker.isTrigger) continue;
                _passageMarkers.Add(marker);
                _passageBlockers.Add(blocker);
            }
        }

        public void SetOpen(bool open)
        {
            if (!_linkPassage)
            {
                if (IsOpen == open)
                {
                    SetMarker(_marker, open, open ? _openSprite : _closedSprite);
                    return;
                }
                ApplyOpenState(open);
                if (_leftGrid != null) _leftGrid.Rebuild();
                if (_rightGrid != null) _rightGrid.Rebuild();
                return;
            }
            FindPassage();
            _passageOwner.FindPassage();
            _passageOwner.ApplyPassageState(open, true);
        }

        private void ApplyPassageState(bool open, bool rebuildNavigation)
        {
            bool changed = IsOpen != open;
            ApplyOpenState(open);
            var grids = new HashSet<NavGrid>();
            foreach (var door in _passageDoors)
            {
                changed |= door.IsOpen != open;
                door.ApplyOpenState(open);
                if (door._leftGrid != null) grids.Add(door._leftGrid);
                if (door._rightGrid != null) grids.Add(door._rightGrid);
            }
            foreach (var blocker in _passageBlockers) if (blocker != null) blocker.enabled = !open;
            foreach (var marker in _passageMarkers) if (marker != null) SetMarker(marker, open, open ? _openSprite : _closedSprite);
            if (rebuildNavigation && changed)
            {
                if (_leftGrid != null) grids.Add(_leftGrid);
                if (_rightGrid != null) grids.Add(_rightGrid);
                foreach (var grid in grids) grid.Rebuild();
            }
        }

        internal void ShowOpenMarker()
        {
            FindPassage();
            _passageOwner.FindPassage();
            var owner = _passageOwner;
            // Boss rewards still gate passage: show the open art without releasing blockers.
            if (owner._marker != null) owner.SetMarker(owner._marker, true, owner._openSprite);
            foreach (var marker in owner._passageMarkers)
                if (marker != null) owner.SetMarker(marker, true, owner._openSprite);
        }

        private void ApplyOpenState(bool open)
        {
            IsOpen = open;
            if (_blocker != null) _blocker.enabled = !open;
            if (_marker != null)
            {
                _marker.enabled = !open || !_hideOpenMarker;
                SetMarker(_marker, open, open ? _openSprite : _closedSprite);
            }
        }

        private void SetMarker(SpriteRenderer marker, bool open, Sprite sprite)
        {
            if (_linkPassage) marker.enabled = !open || !_hideOpenMarker;
            if (sprite != null)
            {
                marker.sprite = sprite;
                marker.color = Color.white;
            }
            else marker.color = open ? new Color(0.19f, 0.62f, 0.53f) : new Color(0.62f, 0.37f, 0.18f);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            FindPassage();
            var owner = _passageOwner;
            owner.Approached?.Invoke(owner, other.attachedRigidbody);
        }
    }
}
