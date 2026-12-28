namespace Arcana.Core;

// El valor cero conserva la IA de las salas y los guardados anteriores.
public enum BotDifficulty { Normal = 0, Easy = 1, Hard = 2 }

public static class BotDifficulties
{
    public static string Name(BotDifficulty level) => level switch
    {
        BotDifficulty.Easy => "Fácil",
        BotDifficulty.Normal => "Normal",
        BotDifficulty.Hard => "Difícil",
        _ => throw new ArgumentOutOfRangeException(nameof(level))
    };
}

// Solo cambia las decisiones del mago. Las reglas de combate y los monstruos son comunes.
internal readonly record struct BotTactics(float DecisionScale, float HealAt, int ShieldOneIn, float HelpAllyAt)
{
    internal static BotTactics For(BotDifficulty level) => level switch
    {
        BotDifficulty.Easy => new(1.6f, .35f, 16, .40f),
        BotDifficulty.Normal => new(1f, .60f, 8, .55f),
        BotDifficulty.Hard => new(.65f, .65f, 5, .60f),
        _ => throw new ArgumentOutOfRangeException(nameof(level), "Dificultad de los bots desconocida.")
    };
}
