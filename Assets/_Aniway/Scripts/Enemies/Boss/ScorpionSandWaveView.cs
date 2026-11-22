using UnityEngine;

namespace AniWay
{
    // 진한 모래 능선이 피격 범위입니다. 옅은 알갱이는 파도가 도착할 방향만 알려 줍니다.
    public sealed class ScorpionSandWaveView : MonoBehaviour
    {
        const int CrestPieces = 9;
        const int GrainRows = 5;
        const int GrainColumns = 8;
        readonly Transform[] _grains = new Transform[GrainRows * GrainColumns];
        Transform[] _ridges;
        FrameFx _frontArt;
        SpriteRenderer _crest;
        Transform _front;
        SpriteRenderer _frontRenderer;
        Vector2 _ridgeUnit;
        Sprite _sprite;
        float _span, _length, _thickness;

        internal static ScorpionSandWaveView Create(Transform room, Sprite sprite, Sprite ridge, FrameFx frontArt)
        {
            var root = new GameObject("모래 파도");
            root.transform.SetParent(room, false);
            var view = root.AddComponent<ScorpionSandWaveView>();
            view._sprite = sprite;
            view._front = view.Piece("파면", new Color(0.69f, 0.40f, 0.14f, 0.60f), -2);
            view._frontRenderer = view._front.GetComponent<SpriteRenderer>();
            view._frontArt = frontArt;
            if (frontArt != null)
                view._crest = view.Piece("모래 파도 이펙트", Color.white, -1).GetComponent<SpriteRenderer>();
            else
            {
                view._ridgeUnit = ridge.bounds.size;
                view._ridges = new Transform[CrestPieces];
                for (int i = 0; i < view._ridges.Length; i++)
                {
                    view._ridges[i] = view.Piece("능선", Color.white, -1);
                    view._ridges[i].GetComponent<SpriteRenderer>().sprite = ridge;
                    view._ridges[i].localRotation = Quaternion.Euler(0, 0, -90f);
                }
            }
            for (int i = 0; i < view._grains.Length; i++)
                view._grains[i] = view.Piece("흐르는 모래", new Color(1f, 0.85f, 0.55f, 0.72f), -2);
            root.SetActive(false);
            return view;
        }

        Transform Piece(string label, Color color, int order)
        {
            var item = new GameObject(label);
            item.transform.SetParent(transform, false);
            var renderer = item.AddComponent<SpriteRenderer>();
            renderer.sprite = _sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return item.transform;
        }

        internal void Begin(Vector2 origin, Vector2 direction, float span, float length, float thickness)
        {
            transform.SetPositionAndRotation(origin, Quaternion.Euler(0, 0, MathUtil.AngleOf(direction)));
            _span = span;
            _length = length;
            _thickness = thickness;
            gameObject.SetActive(true);
            Draw(0f, 0f, true);
        }

        internal void Draw(float distance, float elapsed, bool warning)
        {
            float pulse = warning ? 0.78f + 0.22f * Mathf.Sin(elapsed * 14f) : 1f;
            float width = _thickness * pulse;
            Place(_front, distance, 0, width, _length, _sprite.bounds.size);
            if (_crest != null)
            {
                // 능선이 움직일 때는 바탕을 옅게 남겨 연기와 판정 폭이 함께 보이게 합니다.
                _frontRenderer.color = new Color(0.69f, 0.40f, 0.14f, warning ? 0.60f : 0.24f);
                _crest.enabled = !warning;
                if (!warning)
                {
                    _crest.sprite = _frontArt.FrameAt(elapsed);
                    Place(_crest.transform, distance, 0f, _thickness, _length, _crest.sprite.bounds.size);
                }
            }
            else DrawRidges(distance, width, elapsed);
            for (int i = 0; i < _grains.Length; i++)
            {
                int row = i % GrainRows, column = i / GrainRows;
                float x = Mathf.Repeat((column + row * 0.37f) * _span / GrainColumns + elapsed * 2.1f, _span);
                var grain = _grains[i];
                bool ahead = x > distance + _thickness;
                if (grain.gameObject.activeSelf != ahead) grain.gameObject.SetActive(ahead);
                if (ahead) Place(grain, x, (row / (GrainRows - 1f) - 0.5f) * (_length - 0.12f),
                    0.18f + (i % 3) * 0.08f, 0.055f, _sprite.bounds.size);
            }
        }

        void DrawRidges(float distance, float width, float elapsed)
        {
            float step = _length / CrestPieces;
            for (int i = 0; i < _ridges.Length; i++)
            {
                float edge = (i + 0.5f) * step - _length * 0.5f;
                float offset = Mathf.Sin(i * 2.1f + elapsed * 8f) * width * 0.14f;
                Place(_ridges[i], distance + offset, edge, step * 2.1f, width * 3.5f, _ridgeUnit);
            }
        }

        static void Place(Transform part, float x, float y, float width, float height, Vector2 spriteSize)
        {
            part.localPosition = new Vector3(x, y, 0f);
            part.localScale = new Vector3(width / spriteSize.x, height / spriteSize.y, 1f);
        }
    }
}
