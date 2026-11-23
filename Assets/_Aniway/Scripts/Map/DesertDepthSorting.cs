using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AniWay
{
    // Scoped to the authored desert only; restore existing groups when a target leaves.
    [ExecuteAlways, DefaultExecutionOrder(250)]
    public sealed class DesertDepthSorting : MonoBehaviour
    {
        [SerializeField] private Rect[] _rooms;
        private const int DepthBase = 1000;
        private const int CharacterOrder = 1800; // Above props and below the foreground rim (2000).
        private const int UnitsToOrder = 32;
        private readonly List<Target> _targets = new List<Target>();
        private float _nextScan;

        private sealed class Target
        {
            public Transform Root;
            public SortingGroup Group;
            public Collider2D Feet;
            public SpriteRenderer Sprite;
            public bool Owned, IsCharacter;
            public int OriginalLayer, OriginalOrder;
            public bool OriginalEnabled;
        }

        private bool Inside(Vector2 position, float padding = 0f)
        {
            if (_rooms == null) return false;
            foreach (Rect rect in _rooms)
                if (position.x >= rect.xMin - padding && position.x <= rect.xMax + padding &&
                    position.y >= rect.yMin - padding && position.y <= rect.yMax + padding) return true;
            return false;
        }

        private void OnEnable() { _nextScan = 0f; }
        private void OnDisable()
        {
            foreach (Target target in _targets) Restore(target);
            _targets.Clear();
        }

        private void LateUpdate()
        {
            if (!gameObject.scene.IsValid()) return;
            if (Time.realtimeSinceStartup >= _nextScan)
            {
                _nextScan = Time.realtimeSinceStartup + 0.25f;
                Scan();
            }
            for (int i = _targets.Count - 1; i >= 0; i--)
            {
                Target target = _targets[i];
                if (target.Root == null || target.Group == null || !Inside(target.Root.position, 1f))
                {
                    Restore(target);
                    _targets.RemoveAt(i);
                    continue;
                }
                float feet = target.Feet != null && target.Feet.enabled ? target.Feet.bounds.min.y :
                    target.Sprite != null ? target.Sprite.bounds.min.y : target.Root.position.y;
                target.Group.sortingLayerID = 0;
                target.Group.sortingOrder = target.IsCharacter ? CharacterOrder :
                    Mathf.Min(CharacterOrder - 1, DepthBase - Mathf.RoundToInt(feet * UnitsToOrder));
            }
        }

        private void Scan()
        {
            foreach (var room in FindObjectsByType<StageLabRoom>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (room.gameObject.scene != gameObject.scene || !Inside(room.Center)) continue;
                Collider2D[] colliders = room.GetComponentsInChildren<Collider2D>(true);
                foreach (var renderer in room.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer.sprite == null) continue;
                    string label = renderer.name;
                    if (label == "Floor" || label == "Ground" || label == "Sand dune" ||
                        label == "Wall surface" || label.StartsWith("Wall_") || label == "Entrance" ||
                        label.Contains("GateJamb") || label.Contains("Ridge") || label.Contains("SideWall") ||
                        label.Contains("SandFloor") || label.Contains("North") || label.Contains("South") ||
                        label == "Exit_Door" || label.StartsWith("Exit_Door (")) continue;
                    if (renderer.GetComponentInParent<Rigidbody2D>() != null) continue;
                    var collider = renderer.GetComponentInParent<Collider2D>();
                    Transform root = collider != null ? collider.transform : renderer.transform;
                    if (root == room.transform || !Inside(root.position, 0.5f)) continue;
                    // Some existing obstacle art is a sibling of its preserved collider.
                    if (collider == null)
                        foreach (var candidate in colliders)
                            if (!candidate.isTrigger && candidate.enabled &&
                                ((Vector2)candidate.transform.position - (Vector2)root.position).sqrMagnitude < 0.01f)
                            { collider = candidate; break; }
                    Add(root, collider, renderer, false);
                }
            }
            foreach (var body in FindObjectsByType<Rigidbody2D>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (body.gameObject.scene != gameObject.scene || !Inside(body.position, 1f)) continue;
                if (body.GetComponent<PlayerPartyController>() == null && body.GetComponent<EnemyHealth>() == null &&
                    body.GetComponentInChildren<EnemyHealth>() == null) continue;
                Add(body.transform, body.GetComponent<Collider2D>(), null, true);
            }
        }

        private void Add(Transform root, Collider2D feet, SpriteRenderer sprite, bool isCharacter)
        {
            foreach (Target target in _targets)
                if (target.Root != null && (target.Root == root || root.IsChildOf(target.Root))) return;
            var group = root.GetComponent<SortingGroup>();
            bool owned = group == null;
            if (owned)
            {
                group = root.gameObject.AddComponent<SortingGroup>();
                group.hideFlags = HideFlags.DontSave;
            }
            _targets.Add(new Target
            {
                Root = root, Group = group, Feet = feet, Sprite = sprite, Owned = owned, IsCharacter = isCharacter,
                OriginalLayer = group.sortingLayerID, OriginalOrder = group.sortingOrder,
                OriginalEnabled = group.enabled
            });
            group.enabled = true;
        }

        private static void Restore(Target target)
        {
            if (target.Group == null) return;
            if (target.Owned)
            {
                target.Group.enabled = false;
                if (Application.isPlaying) Destroy(target.Group);
                else DestroyImmediate(target.Group);
            }
            else
            {
                target.Group.sortingLayerID = target.OriginalLayer;
                target.Group.sortingOrder = target.OriginalOrder;
                target.Group.enabled = target.OriginalEnabled;
            }
        }
    }
}
