using UnityEngine;

namespace AniWay
{
    [DefaultExecutionOrder(1000)]
    public sealed class EliteLook : MonoBehaviour
    {
        const float ParticleLifetime = 1.55f;

        static readonly Vector2[] OutlineOffsets = { Vector2.left, Vector2.right, Vector2.up, Vector2.down };
        static readonly Color ParticleCore = new Color32(190, 98, 242, 255);
        static readonly Color ParticleEdge = new Color32(137, 52, 204, 255);
        static Sprite _particleSprite;

        readonly SpriteRenderer[] _outline = new SpriteRenderer[OutlineOffsets.Length];
        readonly SpriteRenderer[] _particles = new SpriteRenderer[10];

        SpriteRenderer _body;
        Color _outlineColor;
        float _startedAt;
        float _phaseOffset;

        public void Build(EnemyBrain enemy, EliteRules rules)
        {
            _body = enemy.BodySprite;
            if (_body == null) return;

            EnlargeArt(rules.ArtScale);
            _outlineColor = rules.MarkColor;
            if (rules.OutlineMaterial != null)
            {
                for (int i = 0; i < _outline.Length; i++)
                    _outline[i] = MakeRenderer("Elite Outline", rules.OutlineMaterial);
            }

            if (_body.TryGetComponent(out Animator animator))
            {
                foreach (EliteRules.Visual visual in rules.Visuals)
                {
                    AnimatorOverrideController controller = visual.Controller;
                    if (controller == null || controller.runtimeAnimatorController != animator.runtimeAnimatorController)
                        continue;

                    // Keep the original states and timing, and swap only the art clips.
                    animator.runtimeAnimatorController = controller;
                    break;
                }
            }

            _startedAt = Time.time;
            _phaseOffset = Mathf.Repeat(GetInstanceID() * 0.618f, 1f);
            MakeParticles(rules.OutlineMaterial);
            LateUpdate();
        }

        void EnlargeArt(float scale)
        {
            Transform art = _body.transform;
            if (art == transform || Mathf.Approximately(scale, 1f)) return;

            // Resize a visual-only parent and keep the bottom of the sprite frame anchored.
            Sprite frame = _body.sprite;
            float bottom = frame != null ? frame.bounds.min.y : -0.5f;
            Vector3 foot = art.localRotation * new Vector3(0f, bottom * art.localScale.y, 0f);
            var holder = new GameObject("Elite Art").transform;
            holder.SetParent(art.parent, false);
            holder.localPosition = art.localPosition + (1f - scale) * foot;
            holder.localScale = Vector3.one * scale;
            art.SetParent(holder, false);
            art.localPosition = Vector3.zero;
        }

        SpriteRenderer MakeRenderer(string objectName, Material material)
        {
            var renderer = new GameObject(objectName).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(_body.transform, false);
            if (material != null) renderer.sharedMaterial = material;
            return renderer;
        }

        void MakeParticles(Material material)
        {
            if (_particleSprite == null)
            {
                const int diameter = 5;
                const int center = diameter / 2;
                var texture = new Texture2D(diameter, diameter, TextureFormat.RGBA32, false)
                {
                    name = "Elite Corruption Particle",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                var pixels = new Color32[diameter * diameter];
                for (int y = 0; y < diameter; y++)
                {
                    for (int x = 0; x < diameter; x++)
                    {
                        float distance = new Vector2(x - center, y - center).magnitude;
                        byte opacity = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(2.7f - distance));
                        pixels[y * diameter + x] = new Color32(255, 255, 255, opacity);
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                _particleSprite = Sprite.Create(
                    texture, new Rect(0f, 0f, diameter, diameter), new Vector2(0.5f, 0.5f), diameter);
            }

            for (int i = 0; i < _particles.Length; i++)
            {
                _particles[i] = MakeRenderer("Elite Corruption Particle", material);
                _particles[i].sprite = _particleSprite;
            }
        }

        void LateUpdate()
        {
            if (_body == null) return;
            Sprite frame = _body.sprite;
            float alpha = _body.color.a;
            bool visible = _body.enabled && frame != null && alpha > 0f;
            float pixel = frame != null ? 1f / frame.pixelsPerUnit : 1f / 48f;
            DrawOutline(frame, visible, alpha, pixel);
            DrawParticles(visible, alpha, pixel);
        }

        void OnDisable()
        {
            foreach (SpriteRenderer edge in _outline)
                if (edge != null) edge.enabled = false;
            foreach (SpriteRenderer particle in _particles)
                if (particle != null) particle.enabled = false;
        }

        void DrawOutline(Sprite frame, bool visible, float alpha, float pixel)
        {
            Color color = _outlineColor;
            color.a *= alpha;
            for (int i = 0; i < _outline.Length; i++)
            {
                SpriteRenderer edge = _outline[i];
                if (edge == null) continue;
                edge.enabled = visible;
                if (!visible) continue;

                edge.sprite = frame;
                edge.flipX = _body.flipX;
                edge.flipY = _body.flipY;
                edge.transform.localPosition = OutlineOffsets[i] * pixel;
                edge.sortingLayerID = _body.sortingLayerID;
                edge.sortingOrder = _body.sortingOrder - 1;
                edge.color = color;
            }
        }

        void DrawParticles(bool visible, float alpha, float pixel)
        {
            float elapsed = Time.time - _startedAt;
            Bounds body = _body.bounds;
            for (int i = 0; i < _particles.Length; i++)
            {
                SpriteRenderer particle = _particles[i];
                if (particle == null) continue;
                particle.enabled = visible;
                if (!visible) continue;

                float phase = Mathf.Repeat(elapsed / ParticleLifetime + _phaseOffset + (float)i / _particles.Length, 1f);
                // Stagger the spawn positions and lifetime so particles rise across the whole body.
                float column = ((i * 7) % _particles.Length + 0.5f) / _particles.Length;
                float drift = Mathf.Sin(phase * Mathf.PI) * (i % 2 == 0 ? -0.035f : 0.035f);
                float x = body.center.x + body.size.x * (column - 0.5f + drift);
                float spawnHeight = 0.06f + (i % 4) * 0.14f;
                float y = body.min.y + body.size.y * (spawnHeight + phase * 0.56f);
                particle.transform.position = new Vector3(x, y, body.center.z);
                particle.transform.rotation = Quaternion.identity;
                float size = ((i % 3) switch { 0 => 2.5f, 1 => 2f, _ => 1.5f }) * pixel;
                particle.transform.localScale = new Vector3(size, size, 1f);
                particle.sortingLayerID = _body.sortingLayerID;
                particle.sortingOrder = _body.sortingOrder + 1;

                float fade = Mathf.SmoothStep(0f, 1f, phase / 0.20f) *
                             Mathf.SmoothStep(0f, 1f, (1f - phase) / 0.37f);
                Color color = Color.Lerp(ParticleCore, ParticleEdge, phase);
                color.a = alpha * fade * 0.94f;
                particle.color = color;
            }
        }
    }
}
