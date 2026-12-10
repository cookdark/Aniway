using UnityEngine;

namespace AniWay
{
    public sealed class BossWildlifeFxData : ScriptableObject
    {
        public const string ResourceName = "BossWildlifeFxData";

        [Header("악어 패턴")]
        public BossAreaPattern Mud, Ambush, Bite, Roll;
        public BossTailSweepPattern Tail;
        [Header("악어 이펙트")]
        public FxSlot MudFlight = new(), MudPuddle = new(), MudBurst = new();
        public FxSlot AmbushDive = new(), AmbushTravel = new(), AmbushEmerge = new();
        public FxSlot BiteHit = new(), DeathRoll = new(), Binding = new(), TailSwipe = new();

        [Header("전갈 패턴")]
        public BossAreaPattern Spread, SandLaunch, SandBurrow, Silence;
        public BossHomingPattern Sting;
        [Header("전갈 이펙트")]
        public FxSlot PoisonPuddle = new(), SandBurst = new(), SilenceFan = new(), SilenceIcon = new();
        public FxSlot VenomCharge = new(), SandSting = new(), HomingSting = new(), ChargedSting = new(), PoisonSplash = new();
    }
}
