using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>오염 기둥. 몸은 막지 않는다. 정화 진행도를 가지고, 정화가 끊기면 줄어들고, 끝난 기둥은 그대로 남는다.
    /// 정화 입력은 BossPurifyChannel이 보고 Advance를 부른다.</summary>
    public class BossPillar : MonoBehaviour
    {
        [SerializeField] SpriteRenderer _sprite;
        [SerializeField] Color _dirtyColor = new Color(0.62f, 0.3f, 0.85f);
        [SerializeField] Color _cleanColor = new Color(0.6f, 0.9f, 1f);

        BossData _settings;
        int _lastAdvanceFrame = -1;

        public float Progress { get; private set; }
        public bool IsDone { get; private set; }
        public event Action Completed;

        public void Setup(BossData settings)
        {
            _settings = settings;
            transform.localScale = Vector3.one * (settings.PillarRadius * 2f);   // 그림은 지름 1m 기준
            Paint();
        }

        /// <summary>발밑에서 기둥 가장자리까지의 거리.</summary>
        public float EdgeDistance(Vector2 feet) => Mathf.Max(0f, Vector2.Distance(feet, transform.position) - _settings.PillarRadius);

        /// <summary>이번 프레임만큼 정화한다.</summary>
        public void Advance(float deltaTime)
        {
            if (IsDone) return;
            _lastAdvanceFrame = Time.frameCount;
            Progress = Mathf.Min(1f, Progress + deltaTime / _settings.PillarPurifySeconds);
            Paint();
            if (Progress >= 1f) Complete();
        }

        /// <summary>바로 끝낸다(시험 키).</summary>
        public void Complete()
        {
            if (IsDone) return;
            IsDone = true;
            Progress = 1f;
            Paint();
            Completed?.Invoke();
        }

        // 지난 프레임에 정화하지 않았으면 줄어든다
        void Update()
        {
            if (IsDone || _settings == null || Progress <= 0f || _lastAdvanceFrame >= Time.frameCount - 1) return;
            Progress = Mathf.Max(0f, Progress - _settings.PillarDecayPerSecond * Time.deltaTime);
            Paint();
        }

        void Paint()
        {
            if (_sprite != null) _sprite.color = Color.Lerp(_dirtyColor, _cleanColor, Progress);
        }
    }
}
