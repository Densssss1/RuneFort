using System;

public enum Team { Player, Enemy }
public enum Lane { Left, Right }
public enum CardKind { Unit, Spell }
public enum MovementLayer { Ground, Air }

[Flags]
public enum TargetMask
{
    None = 0,
    Ground = 1 << 0,
    Air = 1 << 1,
    Buildings = 1 << 2,
    GroundAndBuildings = Ground | Buildings,
    All = Ground | Air | Buildings
}

public enum MatchResult { None, Victory, Defeat, Draw }
