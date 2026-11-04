using System;

namespace AniWay
{
    [Flags]
    public enum PlayerTraitKind
    {
        None = 0,
        FoxFire = 1,
        WindStep = 2,
        PoisonFangs = 4,
        TurtleShell = 8,
        RhinoImpact = 16,
        PlatypusOpening = 32,
    }
}
