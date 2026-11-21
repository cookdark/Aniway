using UnityEngine;

namespace AniWay
{
    /// <summary>공격 예고 표시. 원·직사각형은 스프라이트 하나를 바꿔 끼워 그리고, 부채꼴은 삼각형을 부채처럼 이어 붙인 메시로 그린다.
    /// 적 프리팹의 자식 'Telegraph' 오브젝트에 붙인다. 그림은 적의 자식이라, 넉백으로 밀리면 몸을 따라간다(몸에 붙은 공격).
    /// 바닥 지점 공격(포물선 착탄·도약 착지)의 원만 처음 자리에 고정한다(followBody: false).</summary>
    public class AttackTelegraph : MonoBehaviour
    {
        [SerializeField] SpriteRenderer _shape;     // 원·직사각형용
        [SerializeField] Sprite _circleSprite;      // Unity 기본 Circle 스프라이트
        [SerializeField] Sprite _squareSprite;      // Unity 기본 Square 스프라이트
        [SerializeField] Color _color = new Color(1f, 0.3f, 0.2f, 0.45f);
        [SerializeField] Color _sectorColor = new Color(1f, .14f, .10f, .45f);
        [SerializeField] int _sectorSegments = 24;  // 부채꼴을 몇 조각의 삼각형으로 그리나

        SpriteRenderer _lockOutline;
        MeshFilter _sectorFilter;
        MeshRenderer _sectorRenderer;
        Mesh _sectorMesh;
        Material _sectorMaterial;
        static readonly int ColorProperty = Shader.PropertyToID("_Color");
        bool _visible;
        float _shownAt;
        bool _pinned;               // true: 처음 자리에 고정(바닥 지점) / false: 몸을 따라간다
        Vector3 _pinnedPoint;

        void Awake()
        {
            if (_shape == null || _circleSprite == null || _squareSprite == null)
            {
                Debug.LogError($"{name}: AttackTelegraph의 Shape·Circle·Square 스프라이트를 인스펙터에서 연결해야 한다", this);
                enabled = false;
                return;
            }
            // 부채꼴용 자식 오브젝트를 코드로 만든다 (프리팹 설정을 줄이려고)
            var go = new GameObject("Sector");
            go.transform.SetParent(transform, false);
            _sectorFilter = go.AddComponent<MeshFilter>();
            _sectorRenderer = go.AddComponent<MeshRenderer>();
            // 부채꼴은 텍스처 없이 단색을 그리는 재질을 씁니다.
            _sectorMaterial = new Material(Resources.Load<Shader>("EnemySector"));
            _sectorRenderer.sharedMaterial = _sectorMaterial;
            _sectorRenderer.sortingLayerID = _shape.sortingLayerID;
            _sectorRenderer.sortingOrder = _shape.sortingOrder;
            _sectorMesh = new Mesh { name = "Sector" };
            _sectorFilter.sharedMesh = _sectorMesh;
            Hide();
        }

        /// <summary>center에 반지름 radius인 원. followBody면 몸을 따라가고(주변 파동·껍질 파동),
        /// 아니면 처음 자리에 남는다(바닥 지점 — 포물선 착탄·도약 착지).</summary>
        public void ShowCircle(Vector2 center, float radius, bool followBody = true)
        {
            Begin();
            _shape.sprite = _circleSprite;
            _shape.enabled = true;
            _shape.transform.SetPositionAndRotation(center, Quaternion.identity);
            float unit = _circleSprite.bounds.size.x;                  // 스프라이트 1개의 월드 크기
            _shape.transform.localScale = Vector3.one * (radius * 2f / unit);
            _pinned = !followBody;
            _pinnedPoint = center;
        }

        // 원을 움직여도 예고 시작 알림과 색 애니메이션은 다시 시작하지 않습니다.
        internal void MovePinnedCircle(Vector2 center)
        {
            if (!_visible || !_pinned) return;
            _pinnedPoint = center;
            _shape.transform.position = center;
        }

        internal void ShowLockOutline(Sprite ring)
        {
            if (!_visible || !_shape.enabled || _shape.sprite != _circleSprite || ring == null) return;
            if (_lockOutline == null)
            {
                var outline = new GameObject("Locked telegraph outline");
                outline.transform.SetParent(_shape.transform, false);
                _lockOutline = outline.AddComponent<SpriteRenderer>();
                _lockOutline.sortingLayerID = _shape.sortingLayerID;
                _lockOutline.sortingOrder = _shape.sortingOrder + 1;
                _lockOutline.color = new Color(1f, 0.85f, 0.4f);
            }
            _lockOutline.sprite = ring;
            _lockOutline.transform.localScale = Vector3.one * (_circleSprite.bounds.size.x / ring.bounds.size.x);
            _lockOutline.enabled = true;
        }

        /// <summary>start에서 dir 방향으로 length, 폭 width인 직사각형.</summary>
        public void ShowLine(Vector2 start, Vector2 dir, float length, float width, bool followBody = true)
        {
            Begin();
            _shape.sprite = _squareSprite;
            _shape.enabled = true;
            dir.Normalize();
            _pinned = !followBody;
            _pinnedPoint = start + dir * (length * 0.5f);
            _shape.transform.SetPositionAndRotation(_pinnedPoint, Quaternion.Euler(0f, 0f, MathUtil.AngleOf(dir)));
            var size = _squareSprite.bounds.size;
            _shape.transform.localScale = new Vector3(length / size.x, width / size.y, 1f);
        }

        /// <summary>origin에서 dir 방향 ±halfAngle, 반지름 radius인 부채꼴.</summary>
        public void ShowSector(Vector2 origin, Vector2 dir, float radius, float halfAngle)
        {
            Begin();
            BuildSector(radius, halfAngle);
            _sectorRenderer.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, 0f, MathUtil.AngleOf(dir)));
            _sectorRenderer.enabled = true;
        }

        public void Hide()
        {
            _visible = false;
            if (_shape != null) _shape.enabled = false;
            if (_lockOutline != null) _lockOutline.enabled = false;
            if (_sectorRenderer != null) _sectorRenderer.enabled = false;
        }

        /// <summary>적·보스가 예고를 보이기 시작할 때(원·직선·부채꼴 모두). 소리처럼 보기만 하는 쪽이 듣는다.</summary>
        internal static event System.Action<AttackTelegraph> AnyShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetEvents() => AnyShown = null;

        void Begin()
        {
            Hide();
            _visible = true;
            _shownAt = Time.time;
            _pinned = false;
            AnyShown?.Invoke(this);
        }

        // 몸을 따라가는 그림은 이 오브젝트(적의 자식)와 같이 저절로 움직인다. 고정한 그림만 매 프레임 처음 자리로 되돌린다
        void LateUpdate() => RefreshPinnedPoint();

        internal void RefreshPinnedPoint()
        {
            if (_visible && _pinned) _shape.transform.position = _pinnedPoint;
        }

        void Update()
        {
            if (!_visible) return;
            // 예고 동안 투명도가 숨 쉬듯 오르내린다 (눈에 띄게)
            float a = Mathf.Lerp(0.3f, 0.7f, Mathf.PingPong((Time.time - _shownAt) * 2.5f, 1f));
            var c = _color; c.a = a;
            _shape.color = c;
            if (_sectorRenderer.enabled)
            {
                Color sector = _sectorColor;
                sector.a = a;
                _sectorMaterial.SetColor(ColorProperty, sector);
            }
        }

        // 부채꼴 메시: 정점 0 = 중심, 나머지는 -halfAngle…+halfAngle을 _sectorSegments로 나눈 호 위의 점.
        // 삼각형 (0, i, i+1)을 이어 붙이면 부채가 된다. 로컬 좌표라 회전은 transform이 맡는다.
        void BuildSector(float radius, float halfAngle)
        {
            int n = Mathf.Max(3, _sectorSegments);
            var verts = new Vector3[n + 2];
            var tris = new int[n * 3];
            verts[0] = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float ang = Mathf.Lerp(-halfAngle, halfAngle, i / (float)n) * Mathf.Deg2Rad;
                verts[i + 1] = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * radius;
            }
            for (int i = 0; i < n; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 2;
            }
            _sectorMesh.Clear();
            _sectorMesh.vertices = verts;
            _sectorMesh.triangles = tris;
            _sectorMaterial.SetColor(ColorProperty, _sectorColor);
            _sectorMesh.RecalculateBounds();
        }

        void OnDestroy()
        {
            if (_sectorMesh != null) Destroy(_sectorMesh);
            if (_sectorMaterial != null) Destroy(_sectorMaterial);
        }
    }
}
