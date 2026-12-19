namespace Arcana.Core;

public enum SurvivalDifficulty { Normal = 0, Easy = 1, Hard = 2, Infernal = 3 }

public static class SurvivalDifficulties
{
    public static float Multiplier(SurvivalDifficulty difficulty) => difficulty switch
    {
        SurvivalDifficulty.Easy => .75f, SurvivalDifficulty.Normal => 1,
        SurvivalDifficulty.Hard => 1.5f, SurvivalDifficulty.Infernal => 2,
        _ => throw new ArgumentException("Dificultad de supervivencia desconocida.")
    };
    // Solo los enemigos generados durante el nivel temporal 1 reciben el alivio.
    // Los multiplicadores nominales se recuperan desde el nivel 2 sin alterar el crecimiento.
    public const float FirstStageMultiplier = .75f;
    public static float EnemyMultiplier(SurvivalDifficulty difficulty, int stage) =>
        Multiplier(difficulty) * (stage == 1 ? FirstStageMultiplier : 1f);
    public static float HealthMultiplier(SurvivalDifficulty difficulty, int stage) =>
        EnemyMultiplier(difficulty, stage);

    public static string Name(SurvivalDifficulty difficulty) => difficulty switch
    {
        SurvivalDifficulty.Easy => "Fácil", SurvivalDifficulty.Normal => "Normal",
        SurvivalDifficulty.Hard => "Difícil", SurvivalDifficulty.Infernal => "Infernal", _ => "Desconocida"
    };
    public static SurvivalDifficulty[] Ordered => [SurvivalDifficulty.Easy, SurvivalDifficulty.Normal, SurvivalDifficulty.Hard, SurvivalDifficulty.Infernal];
    public static string Description(SurvivalDifficulty difficulty) =>
        string.Create(System.Globalization.CultureInfo.GetCultureInfo("es-ES"),
            $"{Name(difficulty)} · Vida y daño ×{Multiplier(difficulty):0.##} (nivel 1: ×{EnemyMultiplier(difficulty, 1):0.####})");
}
