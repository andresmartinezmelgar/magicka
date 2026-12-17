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
    // El daño conserva la curva original. La reducción de vida se aplica una sola vez.
    public static float HealthMultiplier(SurvivalDifficulty difficulty) =>
        Multiplier(difficulty) * (difficulty is SurvivalDifficulty.Easy or SurvivalDifficulty.Normal ? .75f : 1f);

    public static string Name(SurvivalDifficulty difficulty) => difficulty switch
    {
        SurvivalDifficulty.Easy => "Fácil", SurvivalDifficulty.Normal => "Normal",
        SurvivalDifficulty.Hard => "Difícil", SurvivalDifficulty.Infernal => "Infernal", _ => "Desconocida"
    };
    public static SurvivalDifficulty[] Ordered => [SurvivalDifficulty.Easy, SurvivalDifficulty.Normal, SurvivalDifficulty.Hard, SurvivalDifficulty.Infernal];
    public static string Description(SurvivalDifficulty difficulty) =>
        string.Create(System.Globalization.CultureInfo.GetCultureInfo("es-ES"),
            $"{Name(difficulty)} · Vida ×{HealthMultiplier(difficulty):0.####} · Daño ×{Multiplier(difficulty):0.##}");
}
