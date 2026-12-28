using System.Text.Json;
using System.Text.Json.Nodes;
using Arcana.Core;

internal static class BotDifficultyTests
{
    private static void Check(bool value, string reason)
    { if (!value) throw new InvalidOperationException(reason); }

    private static (GameWorld World, Wizard Bot, Wizard Human) Duel(BotDifficulty level)
    {
        var world = new GameWorld(new() { Mode = GameMode.Duel, BotDifficulty = level, MaxPlayers = 2,
            Seed = 41, PickupSeed = 42 });
        var human = world.AddPlayer("Rival", 0)!;
        var bot = world.AddPlayer("Bot", 1, bot: true)!;
        human.Position = new(10, 0); bot.Position = new(-10, 0);
        return (world, bot, human);
    }

    public static void Run(Action<string, Action> test)
    {
        test("Bots: tres niveles con distinta reacción y puntería, mismas estadísticas", () =>
        {
            Check(Enum.GetValues<BotDifficulty>().Length == 3 && new WorldOptions().BotDifficulty == BotDifficulty.Normal &&
                Protocol.Deserialize<CreateRoomRequest>("{}")!.BotDifficulty == BotDifficulty.Normal, "Nivel predeterminado incorrecto.");
            float Reaction(BotDifficulty level)
            {
                var (world, bot, human) = Duel(level);
                world.Step();
                Check(bot.MaxHealth == human.MaxHealth && bot.Equipment == human.Equipment, "Se alteraron los atributos.");
                Check((Math.Abs(bot.Input.AimY) > .01f) == (level == BotDifficulty.Easy), "Desviación de puntería incorrecta.");
                return bot.BotDecision;
            }
            float normal = Reaction(BotDifficulty.Normal);
            Check(normal is >= .6f and <= 1.1f && Reaction(BotDifficulty.Easy) > normal && Reaction(BotDifficulty.Hard) < normal,
                "La frecuencia de decisión no corresponde al nivel elegido.");
        });

        test("Bots: Difícil conserva cargas y aprovecha la electricidad solo en seco", () =>
        {
            foreach (bool wet in new[] { false, true })
            {
                var (world, bot, human) = Duel(BotDifficulty.Hard);
                human.Position = new(-5, 0); human.Wet = 3;
                bot.Wet = wet ? 3 : 0; bot.Energy = 0; bot.Shield = 100; bot.ShieldTime = 3;
                world.Step();
                Check((bot.Channel?.Has(Element.Lightning) == true) == !wet, "Se ignoró quién estaba mojado.");
            }
            var (arena, caster, rival) = Duel(BotDifficulty.Hard);
            rival.Position = new(0, 0);
            caster.Charging = new([Element.Earth, Element.Earth, Element.Fire]);
            caster.ChargeTime = .2f;
            arena.Step();
            Check(caster.ChargeTime > .2f, "El bot soltó una roca antes de cargarla.");
            caster.Charging = null; caster.BotDecision = 0;
            caster.Channel = new([Element.Arcane, Element.Arcane, Element.Fire]); caster.BeamTicks = 20;
            arena.Step();
            Check(caster.BeamTicks == 21, "El bot interrumpió su propio haz.");
        });

        test("Bots: los aliados curan según su nivel y conservan la selección al continuar", () =>
        {
            foreach (var level in Enum.GetValues<BotDifficulty>())
            {
                var world = new GameWorld(new() { Mode = GameMode.Defense, Map = ArenaMapId.Bastion,
                    SurvivalMap = SurvivalMapSpec.Legacy, MaxPlayers = 2, Bots = 1,
                    BotDifficulty = level, SurvivalDifficulty = SurvivalDifficulty.Infernal });
                var bot = world.Players.Values.Single(); var player = world.AddPlayer("Defensor")!;
                bot.Position = new(-24, 0); player.Position = new(-18, 0);
                player.Health = player.MaxHealth * .57f;
                world.Step();
                Check((bot.Channel?.Healing == true) == (level == BotDifficulty.Hard), "El aliado no respetó el umbral de cura.");
                var save = world.SaveSurvival(player.Id, Guid.NewGuid().ToString("N"));
                var restored = GameWorld.RestoreSurvival(save);
                Check(restored.Options.BotDifficulty == level && restored.Options.SurvivalDifficulty == SurvivalDifficulty.Infernal &&
                    restored.Players.Count == 2, "Se mezclaron las dificultades o se duplicó un aliado.");
                var old = JsonNode.Parse(save.State.GetRawText())!;
                old["Options"]!.AsObject().Remove("BotDifficulty");
                Check(GameWorld.RestoreSurvival(save with { State = JsonSerializer.SerializeToElement(old) })
                    .Options.BotDifficulty == BotDifficulty.Normal, "El guardado anterior no mantiene el nivel Normal.");
            }
        });
    }
}
