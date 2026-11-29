using UnityEngine;

namespace AniWay
{
    /// <summary>공격 예고 표시. 원·직사각형은 스프라이트 하나를 바꿔 끼워 그리고, 부채꼴은 삼각형을 부채처럼 이어 붙인 메시로 그린다.
    /// 적 프리팹의 자식 'Telegraph' 오브젝트에 붙인다. 그림은 적의 자식이라, 넉백으로 밀리면 몸을 따라간다(몸에 붙은 공격).
    /// 바닥 지점 공격(포물선 착탄·도약 착지)의 원만 처음 자리에 고정한다(followBody: false).
    /// 예고를 띄운 쪽이 예고 시간을 알려 주면(FillOver) 같은 그림을 안쪽에 하나 더 그려 그 시간 동안 바깥까지 키운다 → 공격이 나가는 순간 꽉 찬다.</summary>
    public class AttackTelegraph : MonoBehaviour
    {
        [SerializeField] SpriteRenderer _shape;     // 원·직사각형용
        [SerializeField] Sprite _circleSprite;      // Unity 기본 Circle 스프라이트
        [SerializeField] Sprite _squareSprite;      // Unity 기본 Square 스프라이트
        [SerializeField] Color _color = new Color(1f, 0.3f, 0.2f, 0.45f);
        [SerializeField] Color _sectorColor = new Color(1f, .14f, .10f, .45f);
        [SerializeField] int _sectorSegments = 24;  // 부채꼴을 몇 조각의 삼각형으로 그리나
        [Tooltip("차오르는 예고: 아직 안 찬 바깥 모양의 진하기(0~1)")]
        [SerializeField, Range(0f, 1f)] float _emptyAlpha = 0.22f;
        [Tooltip("차오르는 예고: 차오르는 안쪽의 진하기(0~1). 공격 순간 바깥 모양을 다 덮는다")]
        [SerializeField, Range(0f, 1f)] float _fillAlpha = 0.6f;

        const float AnimalImpactSeconds = 0.20f;
        const float AnimalEdgePadding = 0.4f;
        static readonly int AreaProperty = Shader.PropertyToID("_Area");
        static readonly int StateProperty = Shader.PropertyToID("_State");
        static readonly int FillDurationProperty = Shader.PropertyToID("_FillDuration");

        static readonly int BossPreviewProperty = Shader.PropertyToID("_BossPreview");
        static readonly int SmoothFillProperty = Shader.PropertyToID("_SmoothFill");
        static readonly int DroneWarningProperty = Shader.PropertyToID("_DroneWarning");

        Element _animalWarningElement;
        bool _bossPreview;
        bool _droneWarning;
        MeshRenderer _animalRenderer;
        Mesh _animalMesh;
        MaterialPropertyBlock _animalProperties;
        bool _animalShapeVisible;
        float _animalFadeUntil;

        enum AnimalShape { Circle, Line, Sector }

        internal void SetAnimalWarning(Element element, bool bossPreview = false)
        {
            _animalWarningElement = element;
            _bossPreview = bossPreview;
        }

        internal void EnableDroneWarning() => _droneWarning = true;

        SpriteRenderer _lockOutline;
        MeshFilter _sectorFilter;
        MeshRenderer _sectorRenderer;
        Mesh _sectorMesh;
        Material _sectorMaterial;
        SpriteRenderer _fill;               // 원·직사각형 안쪽(같은 그림)
        MeshRenderer _sectorFill;           // 부채꼴 안쪽(같은 메시)
        Material _sectorFillMaterial;
        static readonly int ColorProperty = Shader.PropertyToID("_Color");
        bool _visible;
        float _shownAt;
        bool _pinned;               // true: 처음 자리에 고정(바닥 지점) / false: 몸을 따라간다
        Vector3 _pinnedPoint;
        bool _isLine;               // 직선은 시작점에서 끝으로, 원·부채꼴은 가운데(꼭짓점)에서 바깥으로 찬다
        float _fillFrom;            // 차오르기 시작한 시각
        float _fillSeconds;         // 이 시간 동안 바깥까지 찬다. 0이면 예고 시간을 몰라서 예전처럼 깜빡이기만 한다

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
            BuildFill(go.transform);
            Hide();
        }

        // 차오르는 안쪽: 원·직사각형은 같은 그림을 그림의 자식으로, 부채꼴은 같은 메시를 부채꼴의 자식으로 하나 더 둔다.
        // 자식이라 몸을 따라가거나 고정 자리로 옮겨질 때 같이 움직이고, 크기만 바꾸면 된다
        void BuildFill(Transform sector)
        {
            var fill = new GameObject("Fill");
            fill.transform.SetParent(_shape.transform, false);
            _fill = fill.AddComponent<SpriteRenderer>();
            _fill.sharedMaterial = _shape.sharedMaterial;
            _fill.sortingLayerID = _shape.sortingLayerID;
            _fill.sortingOrder = _shape.sortingOrder + 1;

            var sectorFill = new GameObject("Fill");
            sectorFill.transform.SetParent(sector, false);
            sectorFill.AddComponent<MeshFilter>().sharedMesh = _sectorMesh;
            _sectorFill = sectorFill.AddComponent<MeshRenderer>();
            _sectorFillMaterial = new Material(_sectorMaterial.shader);
            _sectorFill.sharedMaterial = _sectorFillMaterial;
            _sectorFill.sortingLayerID = _shape.sortingLayerID;
            _sectorFill.sortingOrder = _shape.sortingOrder + 1;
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
            ShowAnimalShape(AnimalShape.Circle, radius, radius);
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
                _lockOutline.sortingOrder = _shape.sortingOrder + 2;   // 차오르는 안쪽(+1) 위에
                _lockOutline.color = new Color(1f, 0.85f, 0.4f);
            }
            _lockOutline.sprite = ring;
            _lockOutline.transform.localScale = Vector3.one * (_circleSprite.bounds.size.x / ring.bounds.size.x);
            _lockOutline.enabled = true;
        }

        /// <summary>start에서 dir 방향으로 length, 폭 width인 직사각형.</summary>
        public void ShowLine(Vector2 start, Vector2 dir, float length, float width,
            bool followBody = true, bool smoothFill = false)
        {
            Begin();
            _isLine = true;
            _shape.sprite = _squareSprite;
            _shape.enabled = true;
            dir.Normalize();
            _pinned = !followBody;
            _pinnedPoint = start + dir * (length * 0.5f);
            _shape.transform.SetPositionAndRotation(_pinnedPoint, Quaternion.Euler(0f, 0f, MathUtil.AngleOf(dir)));
            var size = _squareSprite.bounds.size;
            _shape.transform.localScale = new Vector3(length / size.x, width / size.y, 1f);
            ShowAnimalShape(AnimalShape.Line, length * 0.5f, width * 0.5f, smoothFill: smoothFill);
        }

        /// <summary>origin에서 dir 방향 ±halfAngle, 반지름 radius인 부채꼴.</summary>
        public void ShowSector(Vector2 origin, Vector2 dir, float radius, float halfAngle)
        {
            Begin();
            BuildSector(radius, halfAngle);
            _sectorRenderer.transform.SetPositionAndRotation(origin, Quaternion.Euler(0f, 0f, MathUtil.AngleOf(dir)));
            _sectorRenderer.enabled = true;
            ShowAnimalShape(AnimalShape.Sector, radius, radius, halfAngle);
        }

        void ShowAnimalShape(AnimalShape kind, float halfWidth, float halfHeight,
            float halfAngle = 0f, bool smoothFill = false)
        {
            bool droneCharge = _droneWarning && kind == AnimalShape.Line;
            if ((!_bossPreview && !droneCharge && _animalWarningElement == Element.None) ||
                halfWidth <= 0f || halfHeight <= 0f) return;
            if (_animalRenderer == null && !CreateAnimalRenderer()) return;

            Transform area = AreaTransform;
            Transform ink = _animalRenderer.transform;
            ink.SetParent(area, false);
            ink.localPosition = Vector3.zero;
            ink.localRotation = Quaternion.identity;
            // ShowLine and ShowCircle have already scaled their sprite anchor to the attack area.
            Vector3 anchorScale = area.localScale;
            ink.localScale = new Vector3(
                (halfWidth + AnimalEdgePadding) * 2f / anchorScale.x,
                (halfHeight + AnimalEdgePadding) * 2f / anchorScale.y, 1f);

            _animalProperties.SetVector(AreaProperty, new Vector4(halfWidth, halfHeight, halfAngle * Mathf.Deg2Rad, (float)kind));
            _shape.forceRenderingOff = _sectorRenderer.forceRenderingOff = true;
            _animalShapeVisible = true;
            _animalProperties.SetFloat(FillDurationProperty, 0f);
            _animalProperties.SetFloat(BossPreviewProperty, _bossPreview ? 1f : 0f);
            _animalProperties.SetFloat(SmoothFillProperty, smoothFill ? 1f : 0f);
            _animalProperties.SetFloat(DroneWarningProperty, droneCharge ? 1f : 0f);
            ApplyAnimalFill(0f);
            _animalRenderer.enabled = true;
        }

        bool CreateAnimalRenderer()
        {
            Material material = Resources.Load<Material>("AnimalAttackTelegraph");
            if (material == null || !material.shader.isSupported) return false;
            var ink = new GameObject("Animal attack warning");
            ink.transform.SetParent(transform, false);
            _animalMesh = new Mesh { name = "Animal attack warning" };
            _animalMesh.vertices = new Vector3[]
            {
                new(-0.5f, -0.5f, 0f), new(-0.5f, 0.5f, 0f),
                new(0.5f, 0.5f, 0f), new(0.5f, -0.5f, 0f)
            };
            _animalMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            ink.AddComponent<MeshFilter>().sharedMesh = _animalMesh;
            _animalRenderer = ink.AddComponent<MeshRenderer>();
            _animalRenderer.sharedMaterial = material;
            _animalRenderer.sortingLayerID = _shape.sortingLayerID;
            _animalRenderer.sortingOrder = _shape.sortingOrder;
            _animalProperties = new MaterialPropertyBlock();
            return true;
        }

        void ApplyAnimalFill(float progress, float release = -1f)
        {
            _animalProperties.SetVector(StateProperty, new Vector4(progress, release, AnimalEdgePadding, (float)_animalWarningElement));
            _animalRenderer.SetPropertyBlock(_animalProperties);
        }

        internal float CompleteAnimalWarning()
        {
            if (!_animalShapeVisible || _fillSeconds <= 0f)
            {
                Hide();
                return 0f;
            }

            _fillSeconds = 0f;
            _animalFadeUntil = Time.time + AnimalImpactSeconds;
            if (!_pinned) _pinnedPoint = AreaTransform.position;
            _pinned = true;
            ApplyAnimalFill(1f, 0f);
            return AnimalImpactSeconds;
        }

        public void Hide()
        {
            _visible = false;
            _fillSeconds = 0f;
            _animalFadeUntil = 0f;
            _animalShapeVisible = false;
            if (_animalRenderer != null) _animalRenderer.enabled = false;
            if (_shape != null)
            {
                _shape.enabled = false;
                _shape.forceRenderingOff = false;
            }
            if (_lockOutline != null) _lockOutline.enabled = false;
            if (_sectorRenderer != null)
            {
                _sectorRenderer.enabled = false;
                _sectorRenderer.forceRenderingOff = false;
            }
            if (_fill != null) _fill.enabled = false;
            if (_sectorFill != null) _sectorFill.enabled = false;
        }

        /// <summary>지금 보이는 예고의 안쪽을 seconds 동안 바깥까지 차오르게 한다. 실제로 맞는 순간에 한 번 꽉 찬다.
        /// elapsed는 그중 이미 지난 시간 — 던지기 예고에서 찬 만큼 떨어질 자리 원이 이어서 차게 할 때 쓴다.
        /// 시간은 예고를 띄운 쪽(적·보스 두뇌, 전갈 연속 공격, 포물선 탄)만 알아서 그쪽이 부른다.</summary>
        internal void FillOver(float seconds, float elapsed = 0f)
        {
            if (!_visible || seconds <= 0f || _fill == null) return;
            _fillFrom = Time.time - Mathf.Clamp(elapsed, 0f, seconds);
            _fillSeconds = seconds;
            if (_animalShapeVisible)
            {
                _animalProperties.SetFloat(FillDurationProperty, seconds);
                ShowFill();
                return;
            }

            if (_shape.enabled)
            {
                _fill.sprite = _shape.sprite;
                _fill.enabled = true;
            }
            _sectorFill.enabled = _sectorRenderer.enabled;
            ShowFill();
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
            _isLine = false;
            AnyShown?.Invoke(this);
        }

        // 몸을 따라가는 그림은 이 오브젝트(적의 자식)와 같이 저절로 움직인다. 고정한 그림만 매 프레임 처음 자리로 되돌린다
        void LateUpdate() => RefreshPinnedPoint();

        internal void RefreshPinnedPoint()
        {
            if (_visible && _pinned) AreaTransform.position = _pinnedPoint;
        }

        Transform AreaTransform => _shape.enabled ? _shape.transform : _sectorRenderer.transform;

        void Update()
        {
            if (!_visible) return;
            if (_animalFadeUntil > 0f)
            {
                if (Time.time >= _animalFadeUntil) Hide();
                else ApplyAnimalFill(1f, 1f - (_animalFadeUntil - Time.time) / AnimalImpactSeconds);
                return;
            }
            if (_fillSeconds > 0f)
            {
                ShowFill();
                return;
            }
            // 예고 시간을 모르는 예고는 투명도가 숨 쉬듯 오르내린다 (눈에 띄게)
            if (_animalShapeVisible) return;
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

        // 바깥 모양은 옅게 두고, 안쪽 그림을 지난 시간의 비율(0→1)만큼 키운다.
        // 원: 가운데에서 바깥으로(가로·세로 같이). 직선: 시작점에서 끝으로(길이만, 시작 쪽 끝을 그대로 둔다). 부채꼴: 꼭짓점에서 바깥으로
        void ShowFill()
        {
            float progress = Mathf.Clamp01((Time.time - _fillFrom) / _fillSeconds);
            if (_animalShapeVisible)
            {
                ApplyAnimalFill(Mathf.Min(progress, 0.99f));
                return;
            }

            if (_shape.enabled)
            {
                Color empty = _color;
                empty.a = _emptyAlpha;
                _shape.color = empty;
                Color full = _color;
                full.a = _fillAlpha;
                _fill.color = full;
                // 자식 그림을 progress배로 줄이면 그림의 기준점 쪽으로 줄어든다 → 줄어든 만큼 옮겨서 시작 쪽 끝(직선)·가운데(원)를 맞춘다
                Bounds art = _shape.sprite.bounds;
                _fill.transform.localScale = _isLine ? new Vector3(progress, 1f, 1f) : new Vector3(progress, progress, 1f);
                _fill.transform.localPosition = _isLine
                    ? new Vector3(art.min.x * (1f - progress), 0f, 0f)
                    : new Vector3(art.center.x * (1f - progress), art.center.y * (1f - progress), 0f);
            }
            if (_sectorRenderer.enabled)
            {
                Color sector = _sectorColor;
                sector.a = _emptyAlpha;
                _sectorMaterial.SetColor(ColorProperty, sector);
                sector.a = _fillAlpha;
                _sectorFillMaterial.SetColor(ColorProperty, sector);
                _sectorFill.transform.localScale = new Vector3(progress, progress, 1f);   // 메시의 꼭짓점이 원점이라 그대로 키운다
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
            if (_animalMesh != null) Destroy(_animalMesh);
            if (_sectorMesh != null) Destroy(_sectorMesh);
            if (_sectorMaterial != null) Destroy(_sectorMaterial);
            if (_sectorFillMaterial != null) Destroy(_sectorFillMaterial);
        }
    }
}
