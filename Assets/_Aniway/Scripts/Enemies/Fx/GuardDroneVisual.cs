using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyBrain), typeof(EnemyHealth))]
    public sealed class GuardDroneVisual : MonoBehaviour
    {
        SpriteRenderer _body;
        EnemyHealth _health;
        FxSlot _destroy;
        FrameFx _spawn, _move;
        float _spawnedAt;
        bool _destroyed;

        void Awake()
        {
            var brain = GetComponent<EnemyBrain>();
            _body = brain.BodySprite;
            brain.Telegraph?.EnableDroneWarning();
            _health = GetComponent<EnemyHealth>();
            AnimalFxData fx = AnimalFxData.Load();
            if (fx == null) return;
            _spawn = fx.DroneSpawn?.Prefab;
            _move = fx.DroneMove?.Prefab;
            _destroy = fx.DroneDestroy;
        }

        void OnEnable()
        {
            _destroyed = false;
            _spawnedAt = Time.time;
            _health.OnDied.AddListener(ShowDestruction);
            _health.Removed += ShowDestruction;   // 보스가 쓰러지며 한꺼번에 치울 때도 폭발
            Update();
        }

        void Update()
        {
            if (_destroyed || _body == null) return;
            float age = Time.time - _spawnedAt;
            float spawnDuration = _spawn != null ? _spawn.Duration : 0f;
            Sprite frame = age < spawnDuration ? _spawn.FrameAt(age) : _move?.FrameAt(age - spawnDuration);
            if (frame != null) _body.sprite = frame;
        }

        void ShowDestruction()
        {
            _destroyed = true;
            // 드론 몸체가 제거된 뒤에도 폭발 프레임은 씬의 이펙트 풀에서 끝까지 재생합니다.
            if (_body != null && FrameFx.Spawn(_destroy, _body.transform.position, flipX: _body.flipX) != null)
                _body.enabled = false;
        }

        void OnDisable()
        {
            if (_health == null) return;
            _health.OnDied.RemoveListener(ShowDestruction);
            _health.Removed -= ShowDestruction;
        }
    }
}
