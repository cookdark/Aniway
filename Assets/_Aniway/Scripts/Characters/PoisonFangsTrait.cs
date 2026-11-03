using UnityEngine;

namespace AniWay
{
    [DisallowMultipleComponent]
    public sealed class PoisonFangsTrait : MonoBehaviour
    {
        public void Apply(IDamageable target, int stacks)
        {
            if (!target.IsAlive || !(target is Component component)) return;
            var receiver = component.GetComponentInParent<IStatusReceiver>();
            if (receiver != null) receiver.ApplyStatus(new StatusRequest
            { Effect = StatusEffect.Poison, PoisonStacks = stacks, Source = gameObject });
        }
    }
}
