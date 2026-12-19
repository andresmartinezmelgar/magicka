using Arcana.Core;
using System.Reflection;

internal static class SurvivalDifficultyTests
{
    private static object Call(GameWorld w, string method, params object[] args) =>
        typeof(GameWorld).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(w, args)!;
    private static T Field<T>(object value, string name) => (T)value.GetType().GetField(name)!.GetValue(value)!;
    private static void Check(bool value, string reason) { if (!value) throw new Exception(reason); }
    private static void Near(float value, float expected) => Check(Math.Abs(value - expected) < Math.Max(.001f, expected * .00001f), $"{value} != {expected}");
    private static GameWorld World(SurvivalDifficulty level)
    {
        var world = new GameWorld(new() { Mode = GameMode.Defense, Map = ArenaMapId.Bastion,
            SurvivalMap = SurvivalMapSpec.Legacy, SurvivalDifficulty = level, MaxPlayers = 4, Seed = 71 });
        world.AddPlayer("Defensor"); return world;
    }
    public static void Run(Action<string, Action> test)
    {
        test("Supervivencia: cuatro dificultades, vida y poder de todas las especies y daño cuerpo a cuerpo real", () =>
        {
            foreach (var (level, multiplier) in new[] { (SurvivalDifficulty.Easy, .75f), (SurvivalDifficulty.Normal, 1f),
                (SurvivalDifficulty.Hard, 1.5f), (SurvivalDifficulty.Infernal, 2f) })
            {
                var world = World(level); Near(SurvivalDifficulties.Multiplier(level), multiplier);
                float healthFactor = multiplier * .75f;
                Near(SurvivalDifficulties.HealthMultiplier(level, 1), healthFactor);
                Near(SurvivalDifficulties.EnemyMultiplier(level, 1), healthFactor);
                foreach (int stage in new[] { 2, 5, 10 })
                {
                    Near(SurvivalDifficulties.HealthMultiplier(level, stage), multiplier);
                    Near(SurvivalDifficulties.EnemyMultiplier(level, stage), multiplier);
                    Near(DefenseRules.MinionHealth(MinionKind.Melee, stage, 1, level),
                        340 * DefenseRules.EnemyStrength(stage) * multiplier);
                    var later = World(level);
                    typeof(GameWorld).GetField("_defenseDifficulty", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(later, stage);
                    var spawned = Call(later, "SpawnDefenseMinion", MinionKind.Melee, new V2(-25, 0));
                    Near(Field<Wizard>(spawned, "Body").MaxHealth, 340 * DefenseRules.EnemyStrength(stage) * multiplier);
                    Near(Field<float>(spawned, "Strength"), DefenseRules.EnemyStrength(stage) * multiplier);
                }
                Near(DefenseRules.MinionHealth(MinionKind.Melee, 1, 1, level), 340 * healthFactor);
                foreach (var kind in Enum.GetValues<MinionKind>())
                {
                    var minion = Call(world, "SpawnDefenseMinion", kind, new V2(-25, 0));
                    var body = Field<Wizard>(minion, "Body");
                    Near(body.MaxHealth, DefenseRules.MinionHealth(kind, 1, 1, SurvivalDifficulty.Infernal) / 1.5f * healthFactor);
                    Near(body.Health, body.MaxHealth);
                    Near(Field<float>(minion, "Strength"), healthFactor);
                    Near(body.Equipment.Power, DefenseRules.EnemySpellPower(kind) * healthFactor);
                }
                var meleeWorld = World(level); var p = meleeWorld.Players.Values.Single();
                p.Position = new(-25, 0); p.Invulnerable = 0;
                var melee = Call(meleeWorld, "SpawnDefenseMinion", MinionKind.Melee, p.Position + new V2(1, 0));
                melee.GetType().GetField("Attack")!.SetValue(melee, 0f);
                float health = p.Health; Call(meleeWorld, "TickMinion", melee, GameWorld.StepSeconds);
                Near(health - p.Health, DefenseRules.MinionMeleeAttack(MinionKind.Melee) * healthFactor);
                var save = world.SaveSurvival(world.Players.Keys.Single(), Guid.NewGuid().ToString("N"));
                var restored = GameWorld.RestoreSurvival(save);
                Check(restored.Options.SurvivalDifficulty == level && restored.Snapshot().Defense!.SurvivalDifficulty == level,
                    "La dificultad cambió al guardar o restaurar.");
                Near(restored.Snapshot().Defense!.Minions[0].MaxHealth, world.Snapshot().Defense!.Minions[0].MaxHealth);
            }
        });
        test("Disponibilidad: filtros públicos, valores desconocidos y entradas duplicadas", () =>
        {
            var policy = new GameAvailability(); Check(policy.Valid && policy.Allows(GameMode.Defense, ArenaMapId.Bastion), "El estado inicial bloquea supervivencia.");
            Check(!(policy with { DisabledModes = [GameMode.Defense] }).Allows(GameMode.Defense, ArenaMapId.Bastion), "El modo desactivado sigue disponible.");
            Check(!(policy with { DisabledMaps = [ArenaMapId.Bastion] }).Allows(GameMode.Defense, ArenaMapId.Bastion), "El mapa desactivado sigue disponible.");
            Check(!(policy with { DisabledModes = [(GameMode)99] }).Valid && !(policy with { DisabledMaps = [ArenaMapId.Classic, ArenaMapId.Classic] }).Valid,
                "Se aceptan opciones desconocidas o duplicadas.");
            Check(new WorldOptions().SurvivalDifficulty == SurvivalDifficulty.Normal, "Los guardados anteriores dejaron de ser normales.");
        });
    }
}
