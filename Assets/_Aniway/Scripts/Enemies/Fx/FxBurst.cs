using UnityEngine;

namespace AniWay
{
    /// <summary>퍼지며 흐려지는 도형 하나(고리·원). 따로 떨어진 오브젝트라 보스가 사라져도 끝까지 보이고, 다 퍼지면 스스로 지워진다.</summary>
    public class FxBurst : MonoBehaviour
    {
        const float StartSize = 0.2f;   // 처음 크기 = 끝 크기의 20%

        SpriteRenderer _sprite;
        Color _color;
        float _diameter;   // 끝 지름(m)
        float _unit;       // 그림 한 장의 가로(m) — 크기를 맞출 때 나눈다
        float _seconds;
        float _age;

        /// <summary>at에서 radius(m)까지 seconds 동안 퍼진다. delay초 뒤에 시작한다(고리 여러 개를 차례로).</summary>
        public static void Spawn(Sprite sprite, Vector2 at, Color color, float radius, float seconds, float delay = 0f, int order = 20)
        {
            if (sprite == null || seconds <= 0f || radius <= 0f) return;
            var go = new GameObject("FxBurst");
            go.transform.position = at;
            var fx = go.AddComponent<FxBurst>();
            fx._sprite = go.AddComponent<SpriteRenderer>();
            fx._sprite.sprite = sprite;
            fx._sprite.sortingOrder = order;
            fx._color = color;
            fx._diameter = radius * 2f;
            fx._unit = Mathf.Max(0.0001f, sprite.bounds.size.x);
            fx._seconds = seconds;
            fx._age = -delay;
            fx.Paint(0f, delay > 0f);
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age < 0f) return;
            float t = _age / _seconds;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            Paint(t, false);
        }

        // 처음엔 빠르게, 끝에서 느리게 퍼진다(1 − (1 − t)²). 투명도는 끝으로 갈수록 0
        void Paint(float t, bool hidden)
        {
            float eased = 1f - (1f - t) * (1f - t);
            transform.localScale = Vector3.one * (_diameter * Mathf.Lerp(StartSize, 1f, eased) / _unit);
            Color c = _color;
            c.a = hidden ? 0f : _color.a * (1f - t);
            _sprite.color = c;
        }
    }
}
