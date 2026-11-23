#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace AniWay.Editor
{
    public static class DesertAuthoredTilemapCheck
    {
        [MenuItem("AniWay/Checks/Desert authored tilemaps and depth")]
        public static void Run()
        {
            const string path = "Assets/_Aniway/Art/Map/Desert/Tilemaps/Authored48/Desert_Editable_48px.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Tilemap[] maps = root.GetComponentsInChildren<Tilemap>(true);
                Require(maps.Length == 16, "Four authored terrain layers are required per room.");
                int cells = 0;
                foreach (Tilemap map in maps)
                {
                    var renderer = map.GetComponent<TilemapRenderer>();
                    Require(renderer != null && renderer.sharedMaterial != null, "Missing terrain renderer/material.");
                    foreach (Vector3Int position in map.cellBounds.allPositionsWithin)
                    {
                        TileBase tile = map.GetTile(position);
                        if (tile == null) continue;
                        Sprite sprite = map.GetSprite(position);
                        Require(AssetDatabase.Contains(tile) && sprite != null, "Terrain must use persistent tile/sprite assets.");
                        Require(sprite.rect.width == 48 && sprite.rect.height == 48 && sprite.pixelsPerUnit == 48,
                            "Terrain cells must reference native 48 x 48 sprites at 48 PPU.");
                        cells++;
                    }
                    Require(map.name.Contains("Foreground") ? renderer.sortingOrder == 2000 : renderer.sortingOrder < 0,
                        "Foreground/ground sorting layers are reversed.");
                }
                Require(cells == 2073, "Authored desert cell count changed; review the layout.");
                CheckDepth(root.GetComponent<DesertDepthSorting>(), root.scene);
                Debug.Log("PASS: 16 persistent desert tilemaps / 2073 native cells; materials and sprites resolved; " +
                    "actor/obstacle depth swaps correctly and original actor sorting is restored on exit.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void CheckDepth(DesertDepthSorting depth, Scene scene)
        {
            Require(depth != null, "Missing desert depth component.");
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            Type type = typeof(DesertDepthSorting);
            Rect rect = ((Rect[])type.GetField("_rooms", flags).GetValue(depth))[0];
            type.GetField("_nextScan", flags).SetValue(depth, float.PositiveInfinity);
            MethodInfo add = type.GetMethod("Add", flags), update = type.GetMethod("LateUpdate", flags);
            var actor = new GameObject("Depth check actor");
            var obstacle = new GameObject("Depth check obstacle");
            SceneManager.MoveGameObjectToScene(actor, scene);
            SceneManager.MoveGameObjectToScene(obstacle, scene);
            try
            {
                var original = actor.AddComponent<SortingGroup>();
                original.sortingOrder = 15;
                var actorCollider = actor.AddComponent<BoxCollider2D>();
                var obstacleCollider = obstacle.AddComponent<BoxCollider2D>();
                var sprite = obstacle.AddComponent<SpriteRenderer>();
                actor.transform.position = rect.center + Vector2.down;
                obstacle.transform.position = rect.center;
                Physics2D.SyncTransforms();
                add.Invoke(depth, new object[] { actor.transform, actorCollider, null, true });
                add.Invoke(depth, new object[] { obstacle.transform, obstacleCollider, sprite, false });
                update.Invoke(depth, null);
                var obstacleGroup = obstacle.GetComponent<SortingGroup>();
                Require(original.sortingOrder > obstacleGroup.sortingOrder, "Characters must draw in front of props.");
                int characterOrder = original.sortingOrder;
                actor.transform.position = rect.center + Vector2.up * 2f;
                Physics2D.SyncTransforms();
                update.Invoke(depth, null);
                Require(original.sortingOrder == characterOrder && characterOrder > obstacleGroup.sortingOrder,
                    "Characters must stay in front of props regardless of their Y position.");
                actor.transform.position = new Vector3(rect.xMin - 100f, rect.yMin - 100f, 0f);
                update.Invoke(depth, null);
                Require(actor.GetComponent<SortingGroup>() == original && original.sortingOrder == 15,
                    "Leaving desert must restore the original group.");
                type.GetMethod("OnDisable", flags).Invoke(depth, null);
                Require(obstacleGroup == null, "Temporary obstacle group must be removed on disable.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(actor);
                UnityEngine.Object.DestroyImmediate(obstacle);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
