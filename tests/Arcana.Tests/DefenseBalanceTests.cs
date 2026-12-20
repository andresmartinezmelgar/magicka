using Arcana.Core;
using System.Collections;
using System.Reflection;
using System.Text.Json;

internal static class DefenseBalanceTests
{
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static object Field(GameWorld world, string name) => typeof(GameWorld).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(world)!;
    private static void Set(GameWorld world, string name, object value) => typeof(GameWorld).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(world, value);
    private static void Call(GameWorld world, string name, params object[] values) => typeof(GameWorld).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(world, values);
    private static GameWorld World(int bots = 0, DefenseFlow flow = DefenseFlow.Continuous, int seed = 37) => new(new WorldOptions
        { Mode = GameMode.Defense, Map = ArenaMapId.Bastion, SurvivalMap = SurvivalMapSpec.Legacy, MaxPlayers = 4, Bots = bots, DefenseFlow = flow, Seed = seed });
    private static Wizard Enemy(GameWorld world, V2 position)
    {
        Call(world, "SpawnMinion");
        var enemy = ((Dictionary<int, Wizard>)Field(world, "_combatants")).Values.Where(p => p.Team == 1).OrderBy(p => p.Id).Last();
        enemy.Position = position; return enemy;
    }
    private static void Send(GameWorld world, Wizard player, ClientMessage message)
    { message.Sequence = player.LastSequence + 1; world.ApplyMessage(player.Id, message); }
    private static void Cast(GameWorld world, Wizard player, params Element[] elements)
    {
        Send(world, player, new() { Type = "clear" });
        foreach (var element in elements) Send(world, player, new() { Type = "element", Element = element });
        Send(world, player, new() { Type = "cast" });
    }
    private sealed record KillSample(int Defenders, string Spell, float EnemyHealth, double Seconds);
    private static KillSample KillTime(int defenders, Element[] elements)
    {
        var world = World(defenders - 1); var human = world.AddPlayer("Humano")!;
        foreach (var bot in world.Players.Values.Where(p => p.Bot)) { bot.Health = 0; bot.Respawn = 10000; }
        world.Step(); Set(world, "_spawnClock", 10000f); // Solo el objetivo de medición, sin nuevas apariciones.
        human.Position = new(0, 0);
        var target = Enemy(world, new(3, 0));
        typeof(Wizard).GetProperty("Equipment")!.SetValue(target, target.Equipment with { Speed = 0 });
        var minion = ((IDictionary)Field(world, "_minions"))[target.Id]!;
        minion.GetType().GetField("Attack")!.SetValue(minion, 10000f);
        Send(world, human, new() { Type = "input", AimX = 3 });
        Cast(world, human, elements);
        float initial = target.MaxHealth; int ticks = 0;
        while (target.Alive && ticks < 3600) { human.LastInput = world.Time; world.Step(); ticks++; }
        return new(defenders, string.Join('+', elements), initial, ticks / 60.0);
    }
    // La primera fase de aprendizaje termina al pasar de dificultad temporal 1 a 2.
    private const int FirstStageSeconds = 90;
    private sealed record SurvivalSample(string Flow, int Defenders, int Seed, double Seconds, int LivesRemaining, int Kills, int PeakMinions, int? FirstStageLives);
    private static SurvivalSample Survive(int bots, DefenseFlow flow, int seed = 37, int seconds = 180, bool moving = true)
    {
        var world = World(bots, flow, seed); var human = world.AddPlayer("Defensor")!;
        V2[] route = [new(-48, -32), new(48, -32), new(48, 32), new(-48, 32)];
        int peak = 0, ticks = 0, waypoint = 0;
        int? firstStageLives = null;
        for (; ticks < seconds * 60 && !world.MatchEnded; ticks++)
        {
            if (ticks % 120 == 0) Send(world, human, new() { Type = "defense_performance", FramesPerSecond = 60, FrameTime95 = 17 });
            var enemies = ((Dictionary<int, Wizard>)Field(world, "_combatants")).Values.Where(p => p.Team == 1 && p.Alive);
            if (human.Alive && ticks % 12 == 0)
            {
                var target = enemies.OrderBy(p => V2.Distance(p.Position, human.Position)).FirstOrDefault();
                if (V2.Distance(human.Position, route[waypoint]) < 3) waypoint = (waypoint + 1) % route.Length;
                Send(world, human, new() { Type = "input", AimX = target?.Position.X ?? 0, AimY = target?.Position.Y ?? 0,
                    MoveTo = moving, TargetX = route[waypoint].X, TargetY = route[waypoint].Y });
                if (human.ActionCooldown <= 0 && human.Health < human.MaxHealth * 0.45f)
                {
                    Send(world, human, new() { Type = "clear" });
                    for (int i = 0; i < 3; i++) Send(world, human, new() { Type = "element", Element = Element.Life });
                    Send(world, human, new() { Type = "self" });
                }
                else if (target != null && V2.Distance(target.Position, human.Position) < 17 &&
                    (human.Channel == null || human.Channel.Healing)) Cast(world, human, Element.Arcane, Element.Arcane, Element.Fire);
                else if (target == null && human.Channel != null) Send(world, human, new() { Type = "release" });
            }
            world.Step(); peak = Math.Max(peak, enemies.Count());
            if (ticks + 1 == FirstStageSeconds * 60)
                firstStageLives = Math.Max(0, DefenseRules.PlayerLives - human.Deaths);
        }
        var state = world.Snapshot(); SnapshotValidation.Check(state);
        return new(flow.ToString(), bots + 1, seed, ticks / 60.0, Math.Max(0, DefenseRules.PlayerLives - human.Deaths), state.Defense!.TotalKills, peak, firstStageLives);
    }
    private static DefenseSnapshot State(GameWorld world) => world.Snapshot().Defense!;
    private static object[] Plans(GameWorld world) => ((IDictionary)Field(world, "_defenseBotPlans")).Values.Cast<object>().ToArray();
    private static int PlanId(object plan, string field) => (int)plan.GetType().GetField(field)!.GetValue(plan)!;
    private static V2 Goal(object plan) => (V2)plan.GetType().GetField("Goal")!.GetValue(plan)!;
    private static void Advance(GameWorld world, int ticks) { for (int i = 0; i < ticks; i++) world.Step(); }
    private static Wizard TrainingEnemy(GameWorld world, V2 position)
    {
        var target = Enemy(world, position); target.Health = target.MaxHealth = 100000;
        typeof(Wizard).GetProperty("Equipment")!.SetValue(target, target.Equipment with { Speed = 0 });
        var minion = ((IDictionary)Field(world, "_minions"))[target.Id]!;
        minion.GetType().GetField("Attack")!.SetValue(minion, 10000f); return target;
    }
    public static void Run(Action<string, Action> test)
    {
        test("Observatorio: ajustes por sala y registro anónimo de la primera vida", () =>
        {
            var defaults = new GameAvailability();
            Check(defaults.Valid && defaults.Survival.For(SurvivalDifficulty.Normal) == new EnemyTuning(), "La curva inicial ha cambiado.");
            Check(!(defaults with { Survival = new() { Easy = new(0, 100) } }).Valid, "Vida inválida aceptada.");
            Check(!(defaults with { Survival = new() { Hard = new(100, 151) } }).Valid, "Daño inválido aceptado.");
            var world = new GameWorld(new WorldOptions { Mode = GameMode.Defense, Map = ArenaMapId.Bastion,
                SurvivalMap = SurvivalMapSpec.Legacy, MaxPlayers = 4, Seed = 37, EnemyTuning = new(80, 110) });
            var hero = world.AddPlayer("NO_PUBLICAR")!;
            world.Step();
            float enemy = Enemy(world, new(0, 0)).MaxHealth;
            var baseline = World(); baseline.AddPlayer("Humano"); baseline.Step();
            Check(Math.Abs(enemy - Enemy(baseline, new(0, 0)).MaxHealth * .8f) < .001, "Ajuste de vida duplicado o ausente.");
            hero.Invulnerable = 0;
            Call(world, "Damage", hero, 1_000_000f, 0, null);
            var json = world.MatchStatistics(MatchRecordStatus.Left).ToJson();
            var report = MatchStatisticsReport.Parse(json);
            Check(!json.Contains("NO_PUBLICAR") && report.Tuning == new EnemyTuning(80, 110)
                && report.SurvivalPreset == SurvivalDifficulty.Normal && report.Participants!.First().FirstDeathSeconds != null,
                "Faltan datos de la partida o se publicó el nombre.");
        });
        test("Defensa: escalado inicial acotado con uno a cuatro humanos o bots", () =>
        {
            float solo = 0;
            for (int count = 1; count <= 4; count++)
            {
                var world = World(); var humans = Enumerable.Range(0, count).Select(n => world.AddPlayer("Humano " + n)!).ToArray();
                world.Step(); float health = Enemy(world, new(0, 0)).MaxHealth;
                if (count == 1) solo = health;
                // Normal reduce la vida base a 255; cada defensor activo añade un 20 % de esta base.
                float expected = 255f * (1f + (count - 1) * .2f);
                Check(Math.Abs(health - expected) < .002f && health <= solo * 1.61f,
                    $"Vida inicial incorrecta para {count} defensores: {health} / {expected}.");
                var bots = World(count - 1); bots.AddPlayer("Humano"); bots.Step();
                Check(Enemy(bots, new(0, 0)).MaxHealth == health, "El número de bots altera la escala de vida respecto a humanos.");
                if (count == 4)
                {
                    Check(health / solo * DefenseRules.PartyPressure(count) * DefenseRules.PartyDamageMultiplier(count) < 4,
                        "Multiplicó en exceso vida, daño y cantidad para cuatro defensores.");
                    foreach (var human in humans.Skip(1)) world.RemovePlayer(human.Id);
                    world.Step(); Check(Enemy(world, new(1, 0)).MaxHealth == solo, "Se quedó la dificultad del grupo que abandonó.");
                }
            }
        });
        test("Defensa: ataques reales derrotan minions iniciales en pocos segundos", () =>
        {
            foreach (int count in Enumerable.Range(1, 4))
            foreach (var spell in new[] { new[] { Element.Fire, Element.Fire, Element.Fire }, new[] { Element.Arcane, Element.Arcane, Element.Fire } })
            {
                var result = KillTime(count, spell);
                Check(result.Seconds is > 0.2 and < 4, $"{count} defensores, {result.Spell}: {result.Seconds:0.00} segundos.");
            }
        });
        test("Defensa: límite inicial de presión, tiempo gradual y tanques tardíos", () =>
        {
            var world = World(); world.AddPlayer("Humano")!.Position = new(76, 52); Advance(world, 2000);
            Check(State(world).Minions.Length is >= 20 and <= 24, "La horda inicial no alcanzó su nueva densidad o superó el límite inicial.");
            Check(DefenseRules.SpawnLimit(1, 4) == 48 && DefenseRules.SpawnLimit(40, 4) == DefenseRules.MaxMinions,
                "La horda no se adapta al grupo o excede el máximo de enemigos.");
            Check(DefenseRules.TimedDifficulty(89) == 1 && DefenseRules.TimedDifficulty(179) == 2, "El tiempo escaló demasiado deprisa.");
            for (int stage = 1; stage <= 4; stage++)
            {
                var sample = World(); sample.AddPlayer("Humano"); Set(sample, "_defenseDifficulty", stage);
                for (int i = 0; i < 30; i++) Enemy(sample, new(0, 0));
                Check(State(sample).Minions.All(m => m.Kind != MinionKind.Tank), "Apareció un tanque durante la preparación inicial.");
            }
        });
        test("Defensa: bots reparten amenazas y alternan tipos de hechizo sin apelotonarse", () =>
        {
            var world = World(3); world.AddPlayer("Humano")!.Position = new(-25, 0);
            foreach (var bot in world.Players.Values.Where(p => p.Bot)) bot.Position = new(-25, 0);
            TrainingEnemy(world, new(-20, -2)); TrainingEnemy(world, new(-19, 0)); TrainingEnemy(world, new(-20, 2));
            world.Step(); var plans = Plans(world);
            Check(plans.Length == 3 && plans.Select(p => PlanId(p, "TargetId")).Distinct().Count() == 3, "Los tres bots persiguen al mismo objetivo.");
            Check(plans.All(p => world.Walkable(Goal(p))), "Asignó una posición fuera del mapa.");
            var bots = world.Players.Values.Where(p => p.Bot).ToArray();
            var observed = new HashSet<SpellShape>();
            for (int tick = 0; tick < 240; tick++)
            {
                world.Step();
                foreach (var bot in bots)
                {
                    if (bot.Channel is { Healing: false } channel) observed.Add(channel.Shape);
                    if (bot.Charging is { Healing: false } charging) observed.Add(charging.Shape);
                    foreach (var beam in world.Snapshot().Beams.Where(b => b.Owner == bot.Id))
                        observed.Add(beam.Shape);
                }
            }
            Check(observed.Count >= 2, "Los bots vuelven a lanzar siempre el mismo tipo de hechizo.");
            for (int i = 0; i < bots.Length; i++) for (int j = i + 1; j < bots.Length; j++)
                Check(V2.Distance(bots[i].Position, bots[j].Position) > 2, "Los bots siguen apelotonados en combate.");
            SnapshotValidation.Check(world.Snapshot());
        });
        test("Defensa: un sanador por aliado herido mientras otros cubren amenazas", () =>
        {
            var world = World(3); var human = world.AddPlayer("Herido")!; human.Position = new(-25, 2); human.Health = 300;
            foreach (var bot in world.Players.Values.Where(p => p.Bot)) bot.Position = new(-25, 0);
            TrainingEnemy(world, new(-19, -2)); TrainingEnemy(world, new(-19, 0)); TrainingEnemy(world, new(-19, 2));
            world.Step(); var plans = Plans(world);
            Check(plans.Count(p => PlanId(p, "HealTargetId") == human.Id) == 1 && plans.Count(p => PlanId(p, "TargetId") != 0) == 2,
                "Todos dejaron la defensa para curar al mismo aliado.");
            Advance(world, 120); Check(human.Health > 300, "El sanador no curó al aliado real.");
        });
        test("Defensa: el bot que se cura no atrae a todos los sanadores", () =>
        {
            var world = World(3); world.AddPlayer("Humano"); Set(world, "_spawnClock", 10000f);
            var wounded = world.Players.Values.Where(p => p.Bot).OrderBy(p => p.Id).Skip(1).First(); wounded.Health = 300;
            TrainingEnemy(world, new(-20, 0)); world.Step();
            var healing = Plans(world).Where(p => PlanId(p, "HealTargetId") != 0).ToArray();
            Check(healing.Count(p => PlanId(p, "HealTargetId") == wounded.Id) == 1, "Dos bots curan al bot que ya se está curando.");
            Check(Plans(world).Count(p => PlanId(p, "TargetId") != 0) == 2, "No mantuvo los otros dos puestos de ataque.");
        });
        test("Defensa: un objetivo compartido no agrupa posiciones y una baja libera la asignación", () =>
        {
            var world = World(3); world.AddPlayer("Humano"); Set(world, "_spawnClock", 10000f); var enemy = TrainingEnemy(world, new(-20, 0));
            world.Step(); var plans = Plans(world);
            Check(plans.All(p => PlanId(p, "TargetId") == enemy.Id) && plans.Select(Goal).Distinct().Count() == 3, "No comparten una amenaza única desde posiciones distintas.");
            enemy.Health = 0; Advance(world, 40);
            Check(Plans(world).All(p => PlanId(p, "TargetId") == 0), "Conservó el objetivo muerto.");
            Advance(world, 240); var bots = world.Players.Values.Where(p => p.Bot).ToArray();
            Check(bots.All(p => V2.Distance(p.Position, world.Players.Values.Single(p => !p.Bot).Position) < 18), "Los bots abandonaron al humano sin amenazas.");
            for (int i = 0; i < bots.Length; i++) for (int j = i + 1; j < bots.Length; j++)
                Check(V2.Distance(bots[i].Position, bots[j].Position) > 2, "No repartió los puestos de guardia.");
        });
    }
    public static void Profile(string path, bool verify)
    {
        var kills = Enumerable.Range(1, 4).SelectMany(n => new[] { new[] { Element.Fire }, new[] { Element.Fire, Element.Fire, Element.Fire },
            new[] { Element.Arcane, Element.Arcane, Element.Fire } }.Select(spell => KillTime(n, spell))).ToArray();
        var survival = new[] { DefenseFlow.Continuous }.SelectMany(flow => Enumerable.Range(0, 4).Select(n => Survive(n, flow))).ToArray();
        var stationary = Enumerable.Range(0, 2).Select(n => Survive(n, DefenseFlow.Continuous, moving: false)).ToArray();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, JsonSerializer.Serialize(new { kills, survival, stationary,
            note = "Hechizos reales, sin equipo inicial, oro añadido ni invulnerabilidad. El humano recorre el anillo interior, apunta y se cura. stationary repite la prueba sin moverse. Se mide toda la partida de tres minutos, pero la fase de aprendizaje individual se limita a la primera oleada de 90 segundos." }, new JsonSerializerOptions { WriteIndented = true }));
        foreach (var k in kills) Console.WriteLine($"DEFENSE_KILL_TIME: {k.Defenders} defensores · {k.Spell} · {k.EnemyHealth:0} vida · {k.Seconds:0.00} s");
        foreach (var s in survival) Console.WriteLine($"DEFENSE_SURVIVAL: {s.Flow} · {s.Defenders} defensores · {s.Seconds:0} s · vidas {s.LivesRemaining} · vidas al final de oleada 1: {s.FirstStageLives} · bajas {s.Kills} · pico {s.PeakMinions}");
        foreach (var s in stationary) Console.WriteLine($"DEFENSE_STATIONARY: {s.Defenders} defensores · {s.Seconds:0} s · vidas {s.LivesRemaining} · bajas {s.Kills}");
        if (verify)
        {
            Check(kills.All(k => k.Seconds < (k.Spell == "Fire" ? 7 : 4)), "Un minion inicial tarda demasiado en caer.");
            // Solo la oleada 1 debe recibir el alivio pedido. La segunda conserva la curva normal.
            Check(DefenseRules.TimedDifficulty(FirstStageSeconds - 1) == 1 &&
                DefenseRules.TimedDifficulty(FirstStageSeconds) == 2, "La oleada inicial dejó de durar 90 segundos.");
            Check(survival.All(s => s.Seconds >= FirstStageSeconds && s.FirstStageLives is > 0),
                "No se completa la primera oleada de aprendizaje con alguna vida restante.");
            Check(survival.Where(s => s.Defenders > 1).All(s => s.Seconds >= 180 && s.LivesRemaining > 0),
                "Un grupo no puede combatir durante los tres minutos de referencia.");
            // Conservar visible el indicador histórico individual, sin exigir rebajar la oleada 2.
            foreach (var s in survival.Where(s => s.Defenders == 1 && (s.Seconds < 180 || s.LivesRemaining == 0)))
                Console.WriteLine($"DEFENSE_SOLO_180S_WARNING: {s.Seconds:0} s; el objetivo de tres minutos no se alcanzó tras terminar la primera oleada.");
            Check(stationary.All(s => s.LivesRemaining < 2), "Quedarse quieto sigue anulando la amenaza de la horda.");
            Console.WriteLine("DEFENSE_BALANCE_OK");
        }
    }
}
