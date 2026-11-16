using System;
using UnityEngine;

namespace AniWay
{
    /// <summary>플레이어와 같은 공격 자세를 적의 예고 이후 재생하고, 끝나거나 취소되면 걷기·대기로 돌린다.</summary>
    internal sealed class EnemyAttackMotion
    {
        readonly Animator _animator;
        readonly AnimationClip[] _clips;
        bool _playing;
        float _endsAt;

        internal EnemyAttackMotion(Animator animator)
        {
            _animator = animator;
            _clips = animator != null && animator.runtimeAnimatorController != null
                ? animator.runtimeAnimatorController.animationClips : Array.Empty<AnimationClip>();
        }

        internal void Play(EnemyAttackData attack)
        {
            if (_animator == null || !_animator.isActiveAndEnabled || attack == null) return;
            string action = attack.MovesBody ? "MoveAttack" : "Attack";
            AnimationClip clip = ClipFor(action);
            if (clip == null)
            {
                action = "Attack";
                clip = ClipFor(action);
            }
            if (clip == null) return;

            float duration = attack switch
            {
                ChargeAttackData charge => charge.Duration,
                LeapAttackData leap => leap.Duration,
                _ => clip.length,
            };
            duration = Mathf.Max(0.01f, duration);
            _playing = true;
            _endsAt = Time.time + duration;
            _animator.speed = clip.length / duration;
            _animator.Play(Animator.StringToHash("Base Layer." + action), 0, 0f);
        }

        AnimationClip ClipFor(string action)
        {
            if (!_animator.HasState(0, Animator.StringToHash("Base Layer." + action))) return null;
            foreach (AnimationClip clip in _clips)
                if (clip != null && clip.length > 0f && clip.name.EndsWith("_" + action, StringComparison.Ordinal))
                    return clip;
            return null;
        }

        internal void Tick(bool moving)
        {
            if (_playing && Time.time >= _endsAt) Stop(moving);
        }

        internal void Stop(bool moving)
        {
            if (!_playing) return;
            _playing = false;
            if (_animator == null) return;
            _animator.speed = 1f;
            if (!_animator.isActiveAndEnabled || _animator.runtimeAnimatorController == null) return;
            int state = Animator.StringToHash(moving ? "Base Layer.Walk" : "Base Layer.Idle");
            if (_animator.HasState(0, state)) _animator.Play(state, 0, 0f);
        }
    }
}
