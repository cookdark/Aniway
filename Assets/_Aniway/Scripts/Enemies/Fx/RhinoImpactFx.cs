using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(225)]
    public sealed class RhinoImpactFx : AnimalFxPart
    {
        private const int CellWidth = 40;
        private const int CellHeight = 24;
        private const int PixelsPerUnit = 48;
        private const float ReferenceBodyWidth = 44f / PixelsPerUnit;
        private const int FirstBurst = 3; // 빈 장판, 충전된 표면, 완충 장판 뒤에 발동 프레임이 이어진다.
        private const int BurstFrames = 8;
        private const float BurstFps = 20f;
        private const float HitWidthRatio = 1.65f;
        private const float HitSeconds = 0.42f;
        private const int HitFrontOrder = 18;
        private const float SplashSeconds = 0.25f;
        private static readonly int ChargeId = Shader.PropertyToID("_Charge");
        private static readonly int CellUvId = Shader.PropertyToID("_CellUv");

        private readonly Sprite[,] _frames = new Sprite[6, FirstBurst + BurstFrames];
        private PlayerPartyController _party;
        private PlayerTraits _traits;
        private RhinoImpactTrait _impact;
        private Texture2D _sheet;
        private SpriteRenderer _plate, _burst;
        private Material _plateMaterial;
        private MaterialPropertyBlock _plateProperties;
        private float _impactAt = float.NegativeInfinity;
        private Vector3 _impactPosition;
        private Element _impactElement;
        private float _impactScale;

        protected override void OnWatch(GameObject player)
        {
            _impact = player.GetComponent<RhinoImpactTrait>();
            if (_impact == null) return;
            _party = player.GetComponent<PlayerPartyController>();
            _traits = player.GetComponent<PlayerTraits>();
            _impact.ImpactTriggered += PlayBurst;
            _impact.ImpactHit += PlayHit;
            if (_plate != null) return;
            _sheet = Resources.Load<Texture2D>("RhinoImpactGround");
            Shader shader = Resources.Load<Shader>("RhinoImpactRadial");
            if (_sheet == null || shader == null) return;
            _plate = CreateRenderer("탄력 공격 장판");
            _burst = CreateRenderer("탄력 공격 발동");
            _plateMaterial = new Material(shader);
            _plate.sharedMaterial = _plateMaterial;
            _plateProperties = new MaterialPropertyBlock();
        }

        protected override void OnUnwatch()
        {
            if (_impact != null)
            {
                _impact.ImpactTriggered -= PlayBurst;
                _impact.ImpactHit -= PlayHit;
            }
            _impact = null;
            _party = null;
            _traits = null;
            _impactAt = float.NegativeInfinity;
            Hide();
        }

        private void PlayBurst(Vector2 position, Element element)
        {
            SpriteRenderer body = _party.BodyRenderer;
            PlayerAnimalData animal = _party.CurrentState?.Data;
            if (body == null || animal == null) return;
            _impactAt = Time.time;
            _impactPosition = new Vector3(position.x, position.y, body.transform.position.z);
            _impactElement = element;
            _impactScale = BodyWidth(animal, body) / ReferenceBodyWidth;
        }

        private void PlayHit(IDamageable target, Vector2 position, Element element, bool isTriggerTarget)
        {
            FxSlot slot = element switch
            {
                Element.Fire => Fx.FoxFireHit,
                Element.Water => Fx.TurtlePassiveRipple,
                Element.Wind => Fx.WindImpact,
                Element.Electric => Fx.PlatypusDetectionWave,
                Element.Poison => Fx.CobraFangImpact,
                _ => Fx.RhinoElastic,
            };
            if (slot?.Prefab == null) return;

            Vector2 center = isTriggerTarget ? position + Vector2.up * 0.25f : position;
            SpriteRenderer body = null;
            if (target is Component component && component != null)
            {
                // 적·보스 부품은 MonoBehaviour라 ?. 대신 null 비교(팀 규칙)
                EnemyBrain enemy = component.GetComponentInParent<EnemyBrain>();
                if (enemy != null) body = enemy.BodySprite;
                if (body == null)
                {
                    BossBrain boss = component.GetComponentInParent<BossBrain>();
                    if (boss != null) body = boss.BodySprite;
                }
                if (body == null) body = component.GetComponentInChildren<SpriteRenderer>();
            }
            float width = isTriggerTarget ? 1.25f : 0.62f;
            if (body != null && body.sprite != null)
            {
                Bounds bounds = body.bounds;
                if (isTriggerTarget)
                {
                    center = bounds.center + Vector3.up * Mathf.Min(bounds.size.y * 0.12f, 0.18f);
                    width = Mathf.Clamp(bounds.size.x * HitWidthRatio, 0.90f, 1.75f);
                }
                else
                {
                    center = new Vector2(bounds.center.x, bounds.min.y);
                    width = Mathf.Clamp(bounds.size.x * 0.72f, 0.45f, 0.85f);
                }
            }

            Transform follow = target.IsAlive && body != null ? body.transform : null;
            Vector2 offset = follow != null ? center - (Vector2)follow.position : Vector2.zero;
            float scale = width / (slot.Prefab.Width * slot.Scale);
            float duration = slot.Prefab.Duration;
            float seconds = isTriggerTarget ? HitSeconds : SplashSeconds;
            FrameFx hit = FrameFx.Spawn(slot, center, follow: follow, followOffset: offset,
                scaleMultiplier: scale, duration: duration, speed: duration / seconds);
            if (hit == null) return;
            // 주변 피해는 몸을 덮는 직격 그림 대신 얕은 발밑 파동으로 보인다.
            if (!isTriggerTarget)
            {
                hit.Fit(new Vector2(width, width * 0.42f));
                hit.SetOpacity(0.75f);
            }
            if (body != null)
                hit.SortRelativeTo(body, isTriggerTarget ? Mathf.Max(3, HitFrontOrder - body.sortingOrder) : -1);
        }

        private void LateUpdate()
        {
            if (_plate == null) return;
            SpriteRenderer body = _impact != null ? _party.BodyRenderer : null;
            if (body == null)
            {
                Hide();
                return;
            }

            if (body.enabled && _traits.HasTrait(PlayerTraitKind.RhinoImpact)) DrawPlate(body);
            else _plate.enabled = false;

            float elapsed = Time.time - _impactAt;
            if (elapsed < BurstFrames / BurstFps)
                Draw(_burst, body, Frame(_impactElement, FirstBurst + Mathf.FloorToInt(elapsed * BurstFps)),
                    _impactPosition, _impactScale, -1);
            else _burst.enabled = false;
        }

        private void DrawPlate(SpriteRenderer body)
        {
            PlayerAnimalData animal = _party.CurrentState.Data;
            float width = BodyWidth(animal, body);
            Vector3 center = body.transform.position + Vector3.down * (width * 0.10f);
            Sprite frame = Frame(animal.Element, 0);
            Rect rect = frame.rect;
            _plateProperties.SetVector(CellUvId, new Vector4(rect.x / _sheet.width, rect.y / _sheet.height,
                rect.width / _sheet.width, rect.height / _sheet.height));
            _plateProperties.SetFloat(ChargeId, _impact.IsReady ? 1f : Mathf.Min(_impact.ChargeRatio, 0.9999f));
            Draw(_plate, body, frame, center, width / ReferenceBodyWidth, -2);
            _plate.SetPropertyBlock(_plateProperties);
        }

        private static float BodyWidth(PlayerAnimalData animal, SpriteRenderer body)
        {
            float width = animal.BodyCollision.width > 0f ? animal.BodyCollision.width : ReferenceBodyWidth;
            return width * Mathf.Abs(body.transform.lossyScale.x);
        }

        private SpriteRenderer CreateRenderer(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(transform, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.enabled = false;
            return renderer;
        }

        private Sprite Frame(Element element, int column)
        {
            // 아틀라스는 속성 순서대로 한 행씩 배치한다. 무속성은 땅 그림을 쓴다.
            int row = element >= Element.Fire && element <= Element.Poison ? (int)element - 1 : (int)Element.Earth - 1;
            Sprite sprite = _frames[row, column];
            if (sprite != null) return sprite;
            var rect = new Rect(column * CellWidth, _sheet.height - (row + 1) * CellHeight, CellWidth, CellHeight);
            var pivot = new Vector2(0.5f, column == 0 ? 0.455f : 0.5f);
            sprite = Sprite.Create(_sheet, rect, pivot, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            _frames[row, column] = sprite;
            return sprite;
        }

        private static void Draw(SpriteRenderer renderer, SpriteRenderer body, Sprite sprite,
            Vector3 center, float scale, int order)
        {
            renderer.sprite = sprite;
            renderer.transform.position = center;
            renderer.transform.localScale = Vector3.one * scale;
            renderer.gameObject.layer = body.gameObject.layer;
            renderer.sortingLayerID = body.sortingLayerID;
            renderer.sortingOrder = body.sortingOrder + order;
            renderer.enabled = true;
        }

        private void Hide()
        {
            if (_plate == null) return;
            _plate.enabled = _burst.enabled = false;
        }

        private void OnDestroy()
        {
            foreach (Sprite sprite in _frames)
                if (sprite != null) Destroy(sprite);
            if (_plateMaterial != null) Destroy(_plateMaterial);
        }
    }
}
