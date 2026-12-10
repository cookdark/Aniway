using UnityEngine;

namespace AniWay
{
    /// <summary>적이 나올 자리의 바닥 고리. 정한 시간 동안 줄어들다가 스스로 사라진다.
    /// 원을 선(LineRenderer)으로 한 번 그려 두고, 크기는 오브젝트 Scale로 바꾼다 → 선 굵기는 그대로다.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public class SpawnRing : MonoBehaviour
    {
        [Tooltip("처음 반지름(m)")]
        [SerializeField] float _startRadius = 1.4f;
        [Tooltip("적이 나오는 순간의 반지름(m)")]
        [SerializeField] float _endRadius = 0.5f;
        [Tooltip("원을 몇 조각의 선으로 그리나")]
        [SerializeField] int _segments = 40;

        float _startedAt, _seconds;

        void Awake()
        {
            var line = GetComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = _segments;
            for (int i = 0; i < _segments; i++)
            {
                float angle = 2f * Mathf.PI * i / _segments;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f));   // 반지름 1인 원
            }
            transform.localScale = Vector3.one * _startRadius;
        }

        /// <summary>seconds 동안 보여 준 뒤 스스로 지운다.</summary>
        public void Play(float seconds)
        {
            _startedAt = Time.time;
            _seconds = Mathf.Max(0.01f, seconds);
            Destroy(gameObject, _seconds);
        }

        void Update()
        {
            float t = Mathf.Clamp01((Time.time - _startedAt) / _seconds);
            transform.localScale = Vector3.one * Mathf.Lerp(_startRadius, _endRadius, t);
        }
    }
}
