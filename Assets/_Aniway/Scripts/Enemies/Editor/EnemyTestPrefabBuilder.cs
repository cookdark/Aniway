using UnityEditor;
using UnityEngine;

namespace AniWay
{
    /// <summary>시험용 프리팹을 만든다: 적 + 시험 보스 · 산탄 한 발 · 물방울 포격의 탄. 에디터 전용(Editor 폴더 — 게임 빌드에 안 들어간다).
    /// 같은 경로에 덮어쓴다(지우고 새로 만들지 않는다) → .meta의 GUID가 그대로라서 데이터·씬의 연결이 끊기지 않는다.
    /// Unity는 덮어쓸 때 오브젝트 이름으로 옛 프리팹의 부분과 짝을 지어 안쪽 연결도 지킨다 → 오브젝트 이름을 바꾸지 않는다.</summary>
    static class EnemyTestPrefabBuilder
    {
        const string EnemyFolder = "Assets/_Aniway/Prefabs/Enemies";
        const string ProjectileFolder = EnemyFolder + "/Projectiles";
        public const string PelletPath = ProjectileFolder + "/Projectile_Pellet.prefab";
        public const string WaterDropPath = ProjectileFolder + "/Projectile_WaterDrop.prefab";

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

        /// <summary>이미 있는 적 프리팹을 찾는다. 없으면 멈춘다.</summary>
        public static EnemyBrain LoadEnemy(string fileName)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{fileName}.prefab");
            var brain = go != null ? go.GetComponent<EnemyBrain>() : null;
            if (brain == null) throw new System.InvalidOperationException($"적 프리팹이 없다: {fileName}. 먼저 AniWay → 적 시험 씬 만들기를 누른다");
            return brain;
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
        public static EnemyProjectile BuildPellet(Sprite circle) => BuildShot("Projectile_Pellet", 0.3f, new Color(1f, 0.9f, 0.3f), circle);

        /// <summary>직선 탄 프리팹 하나. 지름(m)과 색만 다르고 구조는 같다.</summary>
        public static EnemyProjectile BuildShot(string fileName, float diameter, Color color, Sprite circle)
        {
            var go = new GameObject(fileName);
            go.layer = Layer("EnemyProjectile");
            AddSprite(go, circle, color, 2);
            Scale(go, diameter, circle);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = circle.bounds.extents.x;                       // 그림 크기와 같게(크기는 Scale이 맡는다)
            go.AddComponent<EnemyProjectile>();
            EnsureFolder(ProjectileFolder);
            return Save(go, $"{ProjectileFolder}/{fileName}.prefab").GetComponent<EnemyProjectile>();
        }

        /// <summary>거북이 물방울 포격의 탄. 구조: 루트(LobProjectile + 착탄 원용 AttackTelegraph — 움직이지 않는다) / Shape(착탄 원) / Drop(날아가는 물방울).
        /// 예전 이름(LobVisual_WaterDrop)의 파일이 있으면 Unity 기능(MoveAsset)으로 옮겨 이름만 바꾼다 → GUID가 그대로라 데이터의 연결이 이어진다.</summary>
        public static GameObject BuildWaterDrop(Sprite circle, Sprite square)
        {
            EnsureFolder(ProjectileFolder);
            string path = WaterDropPath;
            string oldPath = ProjectileFolder + "/LobVisual_WaterDrop.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(oldPath) != null && AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                string error = AssetDatabase.MoveAsset(oldPath, path);
                if (!string.IsNullOrEmpty(error)) throw new System.InvalidOperationException("물방울 프리팹 이름을 바꾸지 못했다: " + error);
            }

            return BuildLob("Projectile_WaterDrop", new Color(0.35f, 0.7f, 1f), circle, square);
        }

        /// <summary>포물선 탄 프리팹 하나. 색만 다르고 구조는 같다.</summary>
        public static GameObject BuildLob(string fileName, Color color, Sprite circle, Sprite square)
        {
            EnsureFolder(ProjectileFolder);
            var root = new GameObject(fileName);
            var shape = AddSprite(Child(root, "Shape", 0), null, Color.white, -1);
            var drop = Child(root, "Drop", 0);
            AddSprite(drop, circle, color, 3);
            Scale(drop, 0.45f, circle);
            var landMark = AddTelegraph(root, shape, circle, square);
            var lob = new SerializedObject(root.AddComponent<LobProjectile>());
            lob.FindProperty("_landMark").objectReferenceValue = landMark;
            lob.FindProperty("_drop").objectReferenceValue = drop.transform;
            lob.ApplyModifiedPropertiesWithoutUndo();
            return Save(root, $"{ProjectileFolder}/{fileName}.prefab");
        }

        /// <summary>BuildEnemy와 같지만, 이미 애니메이션 프리팹(동물 그림 담당이 만든 것 — 몸 판정이 상자)이면 다시 만들지 않고 그대로 돌려준다.
        /// 다시 만들면 원 그림·원 판정으로 덮어써서 애니메이션·몸 상자가 지워지기 때문이다. 이동 시험 코스 메뉴와 같은 기준이다.</summary>
        public static EnemyBrain BuildEnemyUnlessAnimated(string fileName, EnemyData data, Color color, Sprite circle, Sprite square, StatusRules rules)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyFolder}/{fileName}.prefab");
            if (existing != null && existing.TryGetComponent(out BoxCollider2D _) && existing.TryGetComponent(out EnemyBrain brain))
            {
                Debug.Log($"[적 프리팹] {fileName}: 애니메이션 프리팹이라 다시 만들지 않음");
                return brain;
            }
            return BuildEnemy(fileName, data, color, circle, square, rules);
        }

        /// <summary>적 프리팹 하나. 구조: 루트(몸·두뇌·HP·상태 효과) / Body(그림) / Telegraph(예고) / Telegraph/Shape(원·직사각형 그림).
        /// beforeSave를 주면 저장하기 직전에 부른다 — 그 적만의 부품·크기를 더할 때(예: 경비 드론의 그림 부품).</summary>
        public static EnemyBrain BuildEnemy(string fileName, EnemyData data, Color color, Sprite circle, Sprite square,
            StatusRules rules, Sprite bodyArt = null, System.Action<GameObject> beforeSave = null)
        {
            int layer = Layer("Enemy");
            float radius = data.BodyRadius;                           // 몸 크기는 데이터의 숫자 하나를 쓴다
            var root = new GameObject(fileName);
            root.layer = layer;
            var rb = root.AddComponent<Rigidbody2D>();                // Dynamic: 몸끼리 밀어내기는 물리가 한다
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            root.AddComponent<CircleCollider2D>().radius = radius;

            // 몸 그림은 자식에 둔다: 도약 때 그림만 위로 띄우는 연출을 이 자식이 맡는다
            var body = Child(root, "Body", layer);
            Sprite sprite = bodyArt != null ? bodyArt : circle;
            var bodySprite = AddSprite(body, sprite, color, CharacterOrder);
            Scale(body, radius * 2f, sprite);

            // AttackTelegraph는 Telegraph에, 원·직사각형 그림은 그 아래 Shape에 따로 둔다.
            // 같은 오브젝트에 두면 원·직사각형의 크기(Scale)가 코드가 Telegraph 아래에 만드는 부채꼴(Sector)에도 곱해진다
            var telegraphGo = Child(root, "Telegraph", layer);
            var shape = AddSprite(Child(telegraphGo, "Shape", layer), null, Color.white, -1);
            var telegraph = AddTelegraph(telegraphGo, shape, circle, square);

            var brain = root.AddComponent<EnemyBrain>();
            root.AddComponent<EnemyHealth>();
            var b = new SerializedObject(brain);
            b.FindProperty("_data").objectReferenceValue = data;
            b.FindProperty("_telegraph").objectReferenceValue = telegraph;
            b.FindProperty("_sprite").objectReferenceValue = bodySprite;
            b.FindProperty("_targetLayers").intValue = LayerMask.GetMask("Player");
            b.FindProperty("_wallLayers").intValue = LayerMask.GetMask("Wall");
            b.ApplyModifiedPropertiesWithoutUndo();

            // 상태 효과를 받는 곳(팀 기준 5.4): 규칙 에셋 하나를 모든 적이 같이 쓰고, 몸 그림에 상태 색을 섞는다
            var status = new SerializedObject(root.AddComponent<EnemyStatus>());
            status.FindProperty("_rules").objectReferenceValue = rules;
            status.FindProperty("_body").objectReferenceValue = bodySprite;
            status.ApplyModifiedPropertiesWithoutUndo();

            beforeSave?.Invoke(root);
            return Save(root, EnemyFolder + "/" + fileName + ".prefab").GetComponent<EnemyBrain>();
        }

        public static GameObject Child(GameObject parent, string name, int layer)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        // 예고 그림(AttackTelegraph)을 붙이고 원·직사각형 그림을 연결한다
        public static AttackTelegraph AddTelegraph(GameObject host, SpriteRenderer shape, Sprite circle, Sprite square)
        {
            var telegraph = host.AddComponent<AttackTelegraph>();
            var t = new SerializedObject(telegraph);
            t.FindProperty("_shape").objectReferenceValue = shape;
            t.FindProperty("_circleSprite").objectReferenceValue = circle;
            t.FindProperty("_squareSprite").objectReferenceValue = square;
            t.ApplyModifiedPropertiesWithoutUndo();
            return telegraph;
        }

        internal const int CharacterOrder = 10; // PlayerBase body sorting order.

        public static SpriteRenderer AddSprite(GameObject go, Sprite sprite, Color color, int order)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        // 그림의 가로 크기가 size(m)가 되게 Scale을 정한다
        public static void Scale(GameObject go, float size, Sprite sprite) =>
            go.transform.localScale = Vector3.one * (size / sprite.bounds.size.x);

        // 임시 오브젝트를 프리팹 파일로 저장하고 지운다. 이미 있으면 같은 파일에 덮어쓴다
        public static GameObject Save(GameObject temp, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, path, out bool ok);
            Object.DestroyImmediate(temp);
            if (!ok || prefab == null) throw new System.InvalidOperationException($"프리팹을 저장하지 못했다: {path}");
            return prefab;
        }
    }
}
