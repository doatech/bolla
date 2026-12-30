using Dalamud.Game.ClientState.Conditions;

namespace Bolla;

// What the player is doing in the game, from the flags it keeps for that. It has several for the same thing.
internal static class GameState
{
    public static bool ChangingArea => Plugin.Condition[ConditionFlag.BetweenAreas] || Plugin.Condition[ConditionFlag.BetweenAreas51];

    public static bool InDuty =>
        Plugin.Condition[ConditionFlag.BoundByDuty] || Plugin.Condition[ConditionFlag.BoundByDuty56] || Plugin.Condition[ConditionFlag.BoundByDuty95];

    // Where bubbles are only in the way, whoever's they are.
    public static bool HidesBubbles(Configuration config) => Plugin.ClientState.IsGPosing || InDuty || (config.HideInDutyAndCombat && InCombat);

    public static bool InDutyOrCombat => InDuty || InCombat;

    private static bool InCombat => Plugin.Condition[ConditionFlag.InCombat];
}
