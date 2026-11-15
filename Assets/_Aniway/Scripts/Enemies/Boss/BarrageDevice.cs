using UnityEngine;

namespace AniWay
{
    /// <summary>탄막 장치: 정한 시간 동안 팔이 돌며, 간격마다 팔마다 한 발씩 쏜다. 탄은 벽·기둥에 막힌다. 보스가 경직해도 혼자 돈다.</summary>
    public class BarrageDevice : MonoBehaviour
    {
        const float MuzzleOffset = 0.4f;

        BossDevicePattern _pattern;
        ProjectileShot _shot;
        Vector2 _firstArm;
        float _angle, _until, _nextShot;
        bool _running;

        /// <summary>장치가 돌기 시작함. 연출만 듣는다(장치 몸 그림).</summary>
        internal static event System.Action<BarrageDevice> AnyStarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => AnyStarted = null;

        public void Play(BossDevicePattern pattern, ProjectileShot shot, Vector2 firstArm)
        {
            _pattern = pattern;
            _shot = shot;
            _firstArm = firstArm;
            _until = Time.time + pattern.Duration;
            _nextShot = Time.time;
            _running = true;
            AnyStarted?.Invoke(this);
        }

        void Update()
        {
            if (!_running) return;
            if (Time.time >= _until)
            {
                Destroy(gameObject);
                return;
            }
            _angle += _pattern.AngularSpeed * Time.deltaTime;
            transform.rotation = Quaternion.Euler(0f, 0f, _angle);
            while (Time.time >= _nextShot)
            {
                Fire();
                _nextShot += _pattern.Interval;
            }
        }

        void Fire()
        {
            for (int arm = 0; arm < _pattern.Arms; arm++)
            {
                Vector2 dir = MathUtil.Rotate(_firstArm, _angle + arm * 360f / _pattern.Arms);
                ProjectilePool.Get(_pattern.ShotPrefab).Launch(_shot, (Vector2)transform.position + dir * MuzzleOffset, dir);
            }
        }
    }
}
