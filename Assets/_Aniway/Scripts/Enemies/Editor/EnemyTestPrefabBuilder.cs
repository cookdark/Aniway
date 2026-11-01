using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>시험용 프리팹을 만든다: 적 3종 · 산탄 한 발 · 물방울(포물선 탄 모습). 에디터 전용(Editor 폴더 — 게임 빌드에 안 들어간다).
    /// 같은 경로에 덮어쓴다(지우고 새로 만들지 않는다) → .meta의 GUID가 그대로라서 데이터·씬의 연결이 끊기지 않는다.
    /// Unity는 덮어쓸 때 오브젝트 이름으로 옛 프리팹의 부분과 짝을 지어 안쪽 연결도 지킨다 → 오브젝트 이름을 바꾸지 않는다.</summary>
    static class EnemyTestPrefabBuilder
    {
        const string EnemyFolder = "Assets/_Aniway/Prefabs/Enemies";
        const string ProjectileFolder = EnemyFolder + "/Projectiles";

        /// <summary>층 이름 → 번호. 없으면 멈춘다.</summary>
        public static int Layer(string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer < 0) throw new System.InvalidOperationException($"층 '{name}'이 없다. Edit → Project Settings → Tags and Layers를 확인한다");
            return layer;
        }

        /// <summary>그림 파일 안의 스프라이트를 꺼낸다.</summary>
        public static Sprite LoadSprite(string path)
        {
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                if (asset is Sprite sprite) return sprite;
            throw new System.InvalidOperationException($"그림을 찾지 못했다: {path}");
        }

        /// <summary>폴더가 없으면 위에서부터 차례로 만든다.</summary>
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }

        /// <summary>오리너구리 산탄 한 발: Kinematic Rigidbody2D + 트리거 원 + EnemyProjectile, 층 EnemyProjectile.</summary>
        public static EnemyProjectile BuildPellet(Sprite circle)
        {
            var go = new GameObject("Projectile_Pellet");
            go.layer = Layer("EnemyProjectile");
            AddSprite(go, circle, new Color(1f, 0.9f, 0.3f), 2);
            Scale(go, 0.3f, circle);                                   // 지름 0.3m
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = circle.bounds.extents.x;                       // 그림 크기와 같게(크기는 Scale이 맡는다)
            go.AddComponent<EnemyProjectile>();
            EnsureFolder(ProjectileFolder);
            return Save(go, ProjectileFolder + "/Projectile_Pellet.prefab").GetComponent<EnemyProjectile>();
        }

        /// <summary>거북이 물방울 포격이 날아가는 모습. 그림만 있다(판정은 착탄 원이 한다).</summary>
        public static GameObject BuildWaterDrop(Sprite circle)
        {
            var go = new GameObject("LobVisual_WaterDrop");
            AddSprite(go, circle, new Color(0.35f, 0.7f, 1f), 3);
            Scale(go, 0.45f, circle);
            EnsureFolder(ProjectileFolder);
            return Save(go, ProjectileFolder + "/LobVisual_WaterDrop.prefab");
        }

        /// <summary>적 프리팹 하나. 구조: 루트(몸·두뇌·HP) / Body(그림) / Telegraph(예고) / Telegraph/Shape(원·직사각형 그림).</summary>
        public static EnemyBrain BuildEnemy(string fileName, EnemyData data, Color color, float radius, Sprite circle, Sprite square)
        {
            int layer = Layer("Enemy");
            var root = new GameObject(fileName);
            root.layer = layer;
            var rb = root.AddComponent<Rigidbody2D>();                // Dynamic: 몸끼리 밀어내기는 물리가 한다
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            root.AddComponent<CircleCollider2D>().radius = radius;

            // 몸 그림은 자식에 둔다: 도약 때 그림만 위로 띄우는 연출을 이 자식이 맡는다
            var body = Child(root, "Body", layer);
            var bodySprite = AddSprite(body, circle, color, 0);
            Scale(body, radius * 2f, circle);

            // AttackTelegraph는 Telegraph에, 원·직사각형 그림은 그 아래 Shape에 따로 둔다.
            // 같은 오브젝트에 두면 원·직사각형의 크기(Scale)가 코드가 Telegraph 아래에 만드는 부채꼴(Sector)에도 곱해진다
            var telegraphGo = Child(root, "Telegraph", layer);
            var shape = AddSprite(Child(telegraphGo, "Shape", layer), null, Color.white, -1);
            var telegraph = telegraphGo.AddComponent<AttackTelegraph>();
            var t = new SerializedObject(telegraph);
            t.FindProperty("_shape").objectReferenceValue = shape;
            t.FindProperty("_circleSprite").objectReferenceValue = circle;
            t.FindProperty("_squareSprite").objectReferenceValue = square;
            t.ApplyModifiedPropertiesWithoutUndo();

            var brain = root.AddComponent<EnemyBrain>();
            root.AddComponent<EnemyHealth>();
            var b = new SerializedObject(brain);
            b.FindProperty("_data").objectReferenceValue = data;
            b.FindProperty("_telegraph").objectReferenceValue = telegraph;
            b.FindProperty("_sprite").objectReferenceValue = bodySprite;
            b.FindProperty("_targetLayers").intValue = LayerMask.GetMask("Player");
            b.FindProperty("_wallLayers").intValue = LayerMask.GetMask("Wall");
            b.ApplyModifiedPropertiesWithoutUndo();

            return Save(root, EnemyFolder + "/" + fileName + ".prefab").GetComponent<EnemyBrain>();
        }

        static GameObject Child(GameObject parent, string name, int layer)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        static SpriteRenderer AddSprite(GameObject go, Sprite sprite, Color color, int order)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        // 그림의 가로 크기가 size(m)가 되게 Scale을 정한다
        static void Scale(GameObject go, float size, Sprite sprite) =>
            go.transform.localScale = Vector3.one * (size / sprite.bounds.size.x);

        // 임시 오브젝트를 프리팹 파일로 저장하고 지운다. 이미 있으면 같은 파일에 덮어쓴다
        static GameObject Save(GameObject temp, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, path, out bool ok);
            Object.DestroyImmediate(temp);
            if (!ok || prefab == null) throw new System.InvalidOperationException($"프리팹을 저장하지 못했다: {path}");
            return prefab;
        }
    }
}
