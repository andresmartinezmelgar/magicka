using Arcana.Core;
using System.Collections;
using System.Reflection;

internal static class SurvivalTests
{
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static GameWorld World(int bots = 0, int seed = 37) => new(new WorldOptions
        { Mode = GameMode.Defense, Map = ArenaMapId.Bastion, SurvivalMap = SurvivalMapSpec.Legacy, MaxPlayers = 4, Bots = bots, Seed = seed });
    private static object Field(GameWorld w, string name) => typeof(GameWorld).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(w)!;
    private static void Set(GameWorld w, string name, object value) => typeof(GameWorld).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(w, value);
    private static object? Call(GameWorld w, string name, params object[] values) => typeof(GameWorld).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(w, values);
    private static DefenseSnapshot State(GameWorld w) => w.Snapshot().Defense!;
    private static void Advance(GameWorld w, int ticks) { for (int i = 0; i < ticks; i++) w.Step(); }
    private static void Kill(GameWorld w, Wizard target, int owner = 0)
    { target.Invulnerable = 0; Call(w, "Damage", target, 10000000f, owner, null!); }
    private static Wizard Spawn(GameWorld w, MinionKind kind = MinionKind.Melee)
    {
        Check((bool)Call(w, "TrySpawnMinion", kind)!, "No se pudo preparar el enemigo.");
        return ((Dictionary<int, Wizard>)Field(w, "_combatants"))[State(w).Minions.Last().Id];
    }
    private static void Magick(GameWorld w, Wizard player, int slot, V2 target)
    {
        w.ApplyMessage(player.Id, new() { Type = "input", AimX = target.X, AimY = target.Y, Sequence = player.LastSequence + 1 });
        w.ApplyMessage(player.Id, new() { Type = "magick", Slot = slot, Sequence = player.LastSequence + 1 });
    }
    private static void WallAt(GameWorld world, V2 a, V2 b)
    {
        var type = typeof(GameWorld).Assembly.GetType("Arcana.Core.Wall")!;
        var wall = Activator.CreateInstance(type, nonPublic: true)!;
        type.GetField("Id")!.SetValue(wall, 9999);
        type.GetField("A")!.SetValue(wall, a); type.GetField("B")!.SetValue(wall, b);
        type.GetField("Recipe")!.SetValue(wall, new SpellRecipe([Element.Shield, Element.Earth]));
        ((IList)Field(world, "_walls")).Add(wall);
    }
    public static void Run(Action<string, Action> test)
    {
        test("Tutorial: los ejercicios de combate usan entrada, impactos, barreras y autocast reales", () =>
        {
            var lesson = new GameWorld.TutorialScenario(TutorialChapter.Basics, "Aprendiz");
            var w = lesson.World; var p = lesson.Player; var target = lesson.Target!;
            void Send(string type, Element element = default, float move = 0) =>
                Check(w.ApplyMessage(p.Id, new() { Type = type, Sequence = p.LastSequence + 1, Element = element,
                    AimX = target.Position.X, AimY = target.Position.Y, MoveX = move }), "No se aceptó " + type);
            for (int i = 0; i < 48; i++) { Send("input", move: 1); w.Step(); }
            Check(V2.Distance(p.Position, GameWorld.TutorialScenario.MovementGoal) < 1.1f, "No se alcanza la marca de movimiento.");

            lesson.ResetExercise();
            Send("input"); Send("element", Element.Fire); Send("element", Element.Arcane); Send("cast");
            Advance(w, 8);
            Check(target.Health < target.MaxHealth, "La mezcla inicial no alcanzó al objetivo.");
            lesson.ResetExercise();
            Send("input"); Send("element", Element.Shield); Send("cast");
            Check(w.Snapshot().Walls.Any(wall => wall.Owner == p.Id), "El terreno impide crear la barrera del tutorial.");
            lesson.ResetExercise();
            Send("element", Element.Shield); Send("element", Element.Water); Send("self");
            Check(p.Shield > 0 && p.Ward.Contains(Element.Water), "El autocast no aplicó la protección de Agua.");
            lesson.ResetExercise(injured: true);
            Send("element", Element.Life); Send("self");
            Check(p.Health > p.MaxHealth / 2, "El autocast de Vida no recuperó salud.");

            lesson.ResetExercise(injuredAlly: true);
            var ally = lesson.Ally!;
            Check(ally.Team == p.Team && target.Team != p.Team, "El aliado de entrenamiento no pertenece al equipo.");
            w.ApplyMessage(p.Id, new() { Type = "input", Sequence = p.LastSequence + 1, AimX = ally.Position.X, AimY = ally.Position.Y });
            w.ApplyMessage(p.Id, new() { Type = "element", Sequence = p.LastSequence + 1, Element = Element.Life });
            w.ApplyMessage(p.Id, new() { Type = "cast", Sequence = p.LastSequence + 1 });
            Advance(w, 16);
            Check(ally.Health > ally.MaxHealth / 2, "Vida no cura al aliado.");
            lesson.ResetExercise(injured: true);
            Send("element", Element.Shield); Send("element", Element.Life); Send("self");
            Advance(w, 60);
            Check(p.Shield > 0 && p.Health > p.MaxHealth / 2 && p.RegenerationRate > 0, "Escudo + Vida no regenera.");
            lesson.ResetExercise();
            Send("element", Element.Shield); Send("element", Element.Fire); Send("self");
            Check(p.Shield > 0 && p.Ward.Contains(Element.Fire), "Falta la guarda de fuego.");
            lesson.ResetExercise(injuredAlly: true); ally.Health = 0; ally.Respawn = 120;
            w.ApplyMessage(p.Id, new() { Type = "magick", Sequence = p.LastSequence + 1, Slot = 3 });
            Check(ally.Alive, "Reanimación no recupera al aliado de práctica.");

            lesson.ResetExercise();
            Send("input"); Send("element", Element.Water); Send("cast");
            Advance(w, 6);
            Check(target.Wet > 0, "El objetivo de Agua queda fuera de alcance.");
            Send("release"); Send("element", Element.Lightning); Send("cast");
            Advance(w, 6);
            Check(target.Wet > 0 && target.Health < target.MaxHealth, "El ejercicio de Rayo no pudo dañar al objetivo mojado.");
        });
        test("Tutorial: un contacto de 1,5 s exige 90 ticks consecutivos, no el daño residual", () =>
        {
            var lesson = new GameWorld.TutorialScenario(TutorialChapter.Basics, "Aprendiz");
            var world = lesson.World; var player = lesson.Player; var target = lesson.Target!;
            lesson.ResetExercise();
            lesson.ConfigureSustainedContact(target, [Element.Fire]);
            void Send(string type, Element element = default, bool miss = false) =>
                Check(world.ApplyMessage(player.Id, new() { Type = type, Sequence = player.LastSequence + 1,
                    Element = element, AimX = miss ? player.Position.X - 5 : target.Position.X,
                    AimY = miss ? player.Position.Y : target.Position.Y }), "No se aceptó " + type);
            void Hold(int ticks, bool miss = false)
            { for (int i = 0; i < ticks; i++) { Send("input", miss: miss); world.Step(); } }
            void Cast(Element element) { Send("input"); Send("element", element); Send("cast"); }

            Cast(Element.Fire); Hold(1);
            Check(target.Health < target.MaxHealth && !lesson.SustainedContactComplete, "Un solo impacto completó el paso.");
            Send("release"); Hold(100);
            Check(target.Burning > 0 && lesson.SustainedContactProgress == 0, "La quemadura residual contó como ataque.");
            Cast(Element.Fire); Hold(45); Hold(1, miss: true);
            Check(lesson.SustainedContactProgress == 0, "Desviar el chorro no reinició el contacto.");
            Hold(89);
            Check(!lesson.SustainedContactComplete, "Se completó antes de los 90 ticks.");
            Hold(1);
            Check(lesson.SustainedContactComplete, "90 ticks de fuego no completaron el ejercicio.");
            Send("release"); Hold(1);
            Check(lesson.SustainedContactComplete, "Soltar después de 90 ticks perdió un logro válido.");
            lesson.ResetExercise();
            lesson.ConfigureSustainedContact(target, [Element.Lightning]);
            target.Wet = 30;
            Cast(Element.Fire); Hold(90);
            Check(lesson.SustainedContactProgress == 0, "Un elemento distinto completó el ejercicio de Rayo.");
            Send("release");
            target.Wet = 30;
            Cast(Element.Lightning); Hold(90);
            Check(lesson.SustainedContactComplete, "La descarga continua no completó la práctica.");
        });
        test("Tutorial: la curación sostenida usa el aliado correcto y Supervivencia restaura la vida normal", () =>
        {
            var lesson = new GameWorld.TutorialScenario(TutorialChapter.Basics, "Aprendiz");
            lesson.ResetExercise(injuredAlly: true);
            var player = lesson.Player; var ally = lesson.Ally!; var world = lesson.World;
            lesson.ConfigureSustainedContact(ally, [Element.Life]);
            void Send(string type, V2 at) =>
                Check(world.ApplyMessage(player.Id, new() { Type = type, Sequence = player.LastSequence + 1,
                    Element = Element.Life, AimX = at.X, AimY = at.Y }), "No se aceptó " + type);
            Send("input", ally.Position); Send("element", ally.Position); Send("cast", ally.Position);
            for (int i = 0; i < 89; i++) { Send("input", ally.Position); world.Step(); }
            Check(ally.Health > ally.MaxHealth / 2 && !lesson.SustainedContactComplete, "La primera curación completó el paso.");
            Send("input", ally.Position); world.Step();
            Check(lesson.SustainedContactComplete, "90 ticks de Vida sobre el aliado no completaron el paso.");
            lesson.ResetExercise(injuredAlly: true);
            Check(lesson.SustainedContactProgress == 0, "Repetir heredó la práctica anterior.");

            var survival = new GameWorld.TutorialScenario(TutorialChapter.Survival, "Aprendiz");
            float originalHealth = survival.Target!.MaxHealth;
            survival.ConfigureSustainedContact(survival.Target, [Element.Fire]);
            Check(survival.Target.MaxHealth >= 1200, "El enemigo de práctica no resiste el ataque sostenido.");
            survival.PrepareFirstWave();
            Check(survival.Target!.MaxHealth == originalHealth && survival.SustainedContactProgress == 0,
                "La oleada final conservó la vida reforzada o el progreso anterior.");
        });
        test("Tutorial: el mapa de puntos permite capturar y el equipo de ejemplo aplica sus atributos", () =>
        {
            var war = new GameWorld.TutorialScenario(TutorialChapter.Warfare, "Aprendiz");
            war.Player.Position = war.World.Map.ControlPoints[1];
            Advance(war.World, 270);
            Check(war.World.Snapshot().Points.Any(p => p.Id == 1 && p.Owner == war.Player.Team), "No se capturó el punto de práctica.");

            var inventory = new GameWorld.TutorialScenario(TutorialChapter.Inventory, "Aprendiz");
            var player = inventory.Player;
            float fire = player.Equipment.Fire;
            Check(inventory.World.ApplyMessage(player.Id, new() { Type = "defense_equip", Sequence = 1,
                ItemId = inventory.TrainingWeaponId, Slot = (int)EquipmentSlot.Weapon }) &&
                player.Equipment.Fire > fire, "El arma del tutorial no mejoró el atributo de fuego.");
        });
        test("Supervivencia: IA mojada no descarga rayos sobre sí misma", () =>
        {
            var choose = typeof(GameWorld).GetMethod("SafeDefenseBotAttack",
                BindingFlags.NonPublic | BindingFlags.Static)!;
            foreach (float range in new[] { 4f, 7.5f, 13f })
                for (int turn = 0; turn < 14; turn++)
                {
                    var elements = (Element[])choose.Invoke(null, [range, turn, true])!;
                    Check(!elements.Contains(Element.Lightning) && new SpellRecipe(elements).Elements.Length == 3,
                        "La IA mojada conserva una descarga eléctrica peligrosa o receta incompleta.");
                }
        });
        test("Supervivencia: la IA prioriza su elemento más potente y lo alterna con otros ataques", () =>
        {
            var w = World();
            var human = w.AddPlayer("Humano")!;
            var bot = w.AddPlayer("Bot", bot: true, wizardType: WizardType.Pyromancer)!;
            var choose = typeof(GameWorld).GetMethod("AttunedDefenseBotAttack", BindingFlags.NonPublic | BindingFlags.Static)!;
            Check(bot.WizardType == WizardType.Balanced && (Element?)Call(w, "PreferredDefenseBotElement", bot) == null, "Un bot sin equipo tiene afinidad de clase.");
            var random = new Random(21);
            foreach (var (element, stat) in new[]
            {
                (Element.Fire, EquipmentStat.FirePower), (Element.Water, EquipmentStat.WaterPower),
                (Element.Cold, EquipmentStat.ColdPower), (Element.Lightning, EquipmentStat.LightningPower),
                (Element.Earth, EquipmentStat.EarthPower), (Element.Arcane, EquipmentStat.ArcanePower)
            })
            {
                // Se conservan las alternativas para esta selección manual, pese a la venta de descartes del bot.
                var item = EquipmentCatalogue.Generate(random, tier: ItemTier.Mythic, slot: EquipmentSlot.Weapon)
                    with { Bonuses = [new(stat, 0.30f, 0.50f, 0.30f)] };
                Call(w, "GrantDefenseItem", bot, item);
                Check(w.ApplyMessage(human.Id, new() { Type = "defense_bot_equip", DefenseBotId = bot.Id, ItemId = item.Id,
                    Slot = (int)item.Slot, Sequence = human.LastSequence + 1 }), "No se pudo equipar el arma elemental.");
                var preferred = (Element?)Call(w, "PreferredDefenseBotElement", bot);
                Check(preferred == element, $"El equipo no cambió el elemento preferido a {element}.");
                foreach (float distance in new[] { 4f, 8.8f, 13f })
                    for (int turn = 0; turn < 3; turn++)
                    {
                        var spell = new SpellRecipe((Element[])choose.Invoke(null, [element, distance, turn, false])!);
                        Check(spell.Count(element) >= 2 && SpellBalance.Component(spell, element) > 0 && distance <= spell.Range,
                            $"El bot eligió un ataque de {element} sin daño elemental o fuera de alcance.");
                    }
            }

            human.Position = new(-15, 0); bot.Position = new(-24, 0);
            var enemy = Spawn(w); enemy.Position = new(-28.7f, 0);
            Call(w, "PlanDefenseBots", GameWorld.StepSeconds);
            int arcaneTurns = 0;
            for (int turn = 0; turn < 3; turn++)
            {
                bot.BotDecision = bot.ActionCooldown = 0;
                bot.Channel = bot.Charging = null;
                int eventsBefore = w.Snapshot().Events.Length;
                Call(w, "ThinkDefenseBot", bot, 3f); // Avanza el turno de ataque sin mover a los combatientes.
                var elements = (bot.Channel ?? bot.Charging)?.Elements ??
                    w.Snapshot().Events.Skip(eventsBefore).Single(e => e.Kind == "cast").Elements;
                if (elements.Count(e => e == Element.Arcane) >= 2) arcaneTurns++;
            }
            Check(arcaneTurns == 2, "La IA debe favorecer el arma arcana en dos turnos y lanzar otro ataque en el tercero.");
        });
        test("Supervivencia: IA alterna conos, descargas, rocas, hielo y rayos a distancias válidas", () =>
        {
            var choose = typeof(GameWorld).GetMethod("DefenseBotAttack",
                BindingFlags.NonPublic | BindingFlags.Static)!;
            foreach (float distance in new[] { 4.0f, 7.5f, 13f })
            {
                var shapes = new HashSet<SpellShape>();
                var recipes = new HashSet<string>();
                for (int turn = 0; turn < 7; turn++)
                {
                    var selected = (Element[])choose.Invoke(null, [distance, turn])!;
                    var recipe = new SpellRecipe(selected);
                    Check(recipe.Elements.SequenceEqual(selected) && selected.Length == 3,
                        "La IA intentó una combinación incompatible o incompleta.");
                    shapes.Add(recipe.Shape);
                    recipes.Add(string.Join(",", selected));
                    Check(distance <= recipe.Range + 0.001f || recipe.Shape == SpellShape.Rock,
                        "La IA eligió un chorro que no alcanza al objetivo.");
                }
                Check(recipes.Count >= 3 && shapes.Count >= 2,
                    "Los bots vuelven a depender de un único tipo de hechizo.");
                if (distance < 6)
                {
                    foreach (Element cone in new[] { Element.Fire, Element.Water, Element.Cold })
                        Check(Enumerable.Range(0, 7).Any(turn =>
                        {
                            var selected = (Element[])choose.Invoke(null, [distance, turn])!;
                            return selected.All(e => e == cone) && new SpellRecipe(selected).Shape == SpellShape.Spray;
                        }), "Falta uno de los conos elementales de corta distancia.");
                }
                if (distance > 9)
                    Check(!shapes.Contains(SpellShape.Spray), "La IA usa un cono demasiado lejos.");
            }
        });
        test("Supervivencia: Traslación respeta muros, detiene empujes y no cobra un destino bloqueado", () =>
        {
            var w = World(); var player = w.AddPlayer("Salto")!; player.Position = V2.Zero;
            WallAt(w, new(3, -4), new(3, 4)); player.Knockback = new(20, 5);
            player.ActionCooldown = 0.3f; player.Channel = new SpellRecipe([Element.Arcane]);
            Magick(w, player, 1, new(7, 0));
            Check(player.Position.X > 2 && player.Position.X < 3 - ArenaMap.WizardRadius && w.Walkable(player.Position), "El salto atravesó el muro.");
            Check(player.Knockback == V2.Zero && player.Channel == null && player.Energy == 65 && player.MagickCooldowns[1] == 12,
                "El ataque anterior bloqueó el salto, no se interrumpió o no cobró exactamente un lanzamiento.");
            var arrival = player.Position;
            player.ActionCooldown = 0; player.MagickCooldowns[1] = 0;
            Magick(w, player, 1, new(7, 0));
            Check(player.Position == arrival && player.Energy == 65 && player.MagickCooldowns[1] == 0, "Un salto bloqueado gastó energía o recarga.");
        });
        test("Supervivencia: Meteoro espera su aviso, daña minions y protege al lanzador y aliados", () =>
        {
            var w = World(); var player = w.AddPlayer("Meteoro")!; var ally = w.AddPlayer("Aliado")!;
            Set(w, "_spawnClock", 10000f); player.Position = V2.Zero; ally.Position = new(-1, 0);
            player.Invulnerable = ally.Invulnerable = 0;
            var enemy = Spawn(w); enemy.Position = new(1, 0); enemy.Health = enemy.MaxHealth = 10000; enemy.Frozen = 10;
            float own = player.Health, allied = ally.Health;
            Magick(w, player, 2, enemy.Position);
            Check(player.Energy == 25 && w.Snapshot().Fields.Single().Position == enemy.Position, "No respetó el destino ni el coste.");
            Advance(w, 80); Check(enemy.Health == 10000, "Impactó antes del aviso.");
            for (int i = 0; i < 10 && w.Snapshot().Fields.Length > 0; i++) w.Step();
            Check(enemy.Health < 10000 && player.Health == own && ally.Health == allied, "El meteoro no dañó al minion o hirió a un defensor.");
            Check(w.Snapshot().Fields.Length == 0 && w.Snapshot().Events.Any(e => e.Kind == "explosion" && e.Text == "Meteoro"), "No terminó el impacto.");
        });
        test("Supervivencia: Meteoro rechaza patios sin suelo sin gastar energía ni recarga", () =>
        {
            var w = World(); var player = w.AddPlayer("Suelo")!; player.Position = new(18, 0);
            var target = new V2(28, 10);
            Check(!w.Map.Walkable(MagickRules.MeteorTarget(player.Position, target)), "El caso requiere un patio sin suelo.");
            Magick(w, player, 2, target);
            Check(player.Energy == 100 && player.MagickCooldowns[2] == 0 && w.Snapshot().Fields.Length == 0, "Aceptó un destino sin suelo.");
        });
        test("Supervivencia: Reanimar libera al aliado de un muro y conserva el límite de dos vidas", () =>
        {
            var w = World(); var caster = w.AddPlayer("Reanimador")!; var ally = w.AddPlayer("Aliado")!;
            caster.Position = V2.Zero; ally.Position = new(2, 0); Set(w, "_spawnClock", 10000f);
            ally.BuffStacks[(int)BuffKind.Power] = 3; Kill(w, ally);
            WallAt(w, new(2, -2), new(2, 2));
            Check(!w.Walkable(ally.Position) && MagickRules.ReanimationTarget(w.Snapshot(), w.Snapshot().Players.Single(p => p.Id == caster.Id))?.Id == ally.Id,
                "El cliente no identifica al aliado caído.");
            Magick(w, caster, 3, ally.Position);
            Check(ally.Alive && ally.Health == 600 && w.Walkable(ally.Position) && ally.Deaths == 1 && ally.BuffStacks[(int)BuffKind.Power] == 3,
                "El aliado reanimado quedó atrapado, recibió otra vida o perdió sus mejoras.");
            Kill(w, ally); caster.Energy = 100; caster.ActionCooldown = caster.MagickCooldowns[3] = 0;
            Magick(w, caster, 3, ally.Position);
            Check(!ally.Alive && caster.Energy == 100 && caster.MagickCooldowns[3] == 0 &&
                MagickRules.ReanimationTarget(w.Snapshot(), w.Snapshot().Players.Single(p => p.Id == caster.Id)) == null,
                "Un aliado eliminado permite gastar energía o recuperar una tercera vida.");
            SnapshotValidation.Check(w.Snapshot());
        });
        test("Anillos: mapa grande conectado, patios cerrados y portales accesibles", () =>
        {
            var map = ArenaMap.Get(ArenaMapId.Bastion);
            Check(map.HalfWidth == 96 && map.HalfHeight == 72 && map.Teleports.Count == 2, "Tamaño o portales incorrectos.");
            Check(!map.Walkable(new(28, 20)) && map.Walkable(V2.Zero) && !map.ClearPath(V2.Zero, new(76, 52)), "Los patios no impiden el paso.");
            foreach (var destination in map.Teleports.SelectMany(t => new[] { t.A, t.B }).Append(new V2(48, 32)))
            {
                Check(map.Walkable(destination), "Destino fuera del suelo.");
                var path = map.FindPath(V2.Zero, destination);
                Check(path.Length > 0 && V2.Distance(path[^1], destination) < 3, "Un pasillo queda desconectado.");
                var previous = V2.Zero;
                foreach (var point in path) { Check(map.ClearPath(previous, point), "Una ruta atraviesa un patio o pared."); previous = point; }
            }
            for (int i = 0; i < 4; i++) Check(map.Walkable(map.Spawn(0, i)), "Inicio no transitable.");
        });
        test("Supervivencia: radio de aparición móvil y alrededor de todos los humanos", () =>
        {
            var w = World(); var a = w.AddPlayer("A")!; var b = w.AddPlayer("B")!;
            a.Position = new(-76, -52); b.Position = new(76, 52);
            var regions = new HashSet<(bool, bool)>();
            for (int n = 0; n < 80; n++)
            {
                var enemy = Spawn(w); regions.Add((enemy.Position.X > 0, enemy.Position.Y > 0));
                Check(w.Map.Walkable(enemy.Position) && w.Players.Values.All(p => V2.Distance(p.Position, enemy.Position) >= DefenseRules.SafeRadius), "Apareció junto a un defensor.");
                Kill(w, enemy, a.Id); Call(w, "CleanupDefense");
                if (n == 39) { a.Position = new(0, 52); b.Position = new(0, -52); }
            }
            Check(regions.Count == 4, "No se usan todas las regiones del mapa.");
        });
        test("Supervivencia: primera muerte reaparece y segunda elimina sin revivir por magia", () =>
        {
            var w = World(); var a = w.AddPlayer("A")!; var b = w.AddPlayer("B")!; Set(w, "_spawnClock", 10000f);
            Check(State(w).Defenders.All(p => p.LivesRemaining == 2), "No empieza con dos vidas.");
            Kill(w, a); Check(!w.MatchEnded && a.Deaths == 1 && a.Respawn == 4.5f, "Primera muerte incorrecta.");
            Advance(w, 269); Check(!a.Alive, "Reapareció antes del plazo.");
            Advance(w, 2); Check(a.Alive, "No reapareció con su segunda vida.");
            Kill(w, a); Advance(w, 600);
            Check(!a.Alive && a.Deaths == 2 && !w.MatchEnded, "La segunda muerte añadió otra vida o terminó antes que el aliado.");
            Call(w, "Respawn", a); Call(w, "Heal", a, 100000f);
            b.Energy = 100; w.ApplyMessage(b.Id, new() { Type = "magick", Slot = 3, Sequence = b.LastSequence + 1 });
            Check(!a.Alive, "Una curación o reanimación ignoró el límite de vidas.");
            Kill(w, b); Advance(w, 271); Kill(w, b);
            Check(w.MatchEnded && State(w).Defenders.All(p => p.LivesRemaining == 0), "No terminó al agotarse los humanos.");
            SnapshotValidation.Check(w.Snapshot());
        });
        test("Supervivencia: los bots no prolongan una partida con todos los humanos eliminados", () =>
        {
            var w = World(3); var human = w.AddPlayer("Humano")!; Set(w, "_spawnClock", 10000f);
            Kill(w, human); Advance(w, 271); Kill(w, human);
            Check(w.MatchEnded && w.Players.Values.Any(p => p.Bot && p.Alive), "Los bots impiden terminar.");
        });
        test("Supervivencia: desconexión del último humano con vidas concluye para los eliminados", () =>
        {
            var w = World(); var a = w.AddPlayer("A")!; var b = w.AddPlayer("B")!; Set(w, "_spawnClock", 10000f);
            Kill(w, a); Advance(w, 271); Kill(w, a); w.RemovePlayer(b.Id);
            Check(w.MatchEnded, "Quedó una sala eterna sin humanos con vidas.");
        });
        test("Supervivencia: reconectar no reinicia las vidas agotadas", () =>
        {
            var w = World(); var a = w.AddPlayer("A")!; w.AddPlayer("B"); w.AttachDefenseAccount(a.Id, "uid"); Set(w, "_spawnClock", 10000f);
            Kill(w, a); Advance(w, 271); Kill(w, a); w.RemovePlayer(a.Id);
            var reconnect = w.AddPlayer("A")!; w.AttachDefenseAccount(reconnect.Id, "uid"); Advance(w, 600);
            Check(!reconnect.Alive && reconnect.Deaths == 2 && State(w).Defenders.Single(p => p.PlayerId == reconnect.Id).LivesRemaining == 0,
                "Reconectar concedió una tercera vida.");
        });
        test("Supervivencia: colosos variables, únicos, escalados y registrados en la guía", () =>
        {
            var intervals = Enumerable.Range(1, 10).Select(seed => State(World(seed: seed)).NextBossIn).ToArray();
            Check(intervals.All(t => t is >= 120 and <= 180) && intervals.Distinct().Count() > 5, "El primer intervalo no es variable.");
            var w = World(); var p = w.AddPlayer("Humano")!; p.Invulnerable = 10000; Set(w, "_spawnClock", 10000f); Set(w, "_bossClock", 0f);
            w.Step(); var boss = State(w).Minions.Single(m => m.Kind == MinionKind.Boss);
            Check(boss.MaxHealth >= DefenseRules.MinionHealth(MinionKind.Melee, 1, 1) * 10 &&
                State(w).Bestiary.Any(e => e.Kind == MinionKind.Boss) &&
                State(w).Minions.Length > 1,
                "El coloso no tiene más vida o no aparece con sus refuerzos.");
            Set(w, "_bossClock", 0f); Advance(w, 120);
            Check(State(w).Minions.Count(m => m.Kind == MinionKind.Boss) == 1, "Se solapan varios colosos.");
            var body = ((Dictionary<int, Wizard>)Field(w, "_combatants"))[boss.Id]; Kill(w, body, p.Id); w.Step();
            Check(State(w).BossesKilled == 1 && State(w).NextBossIn is >= 90 and <= 150 && State(w).Defenders.Single().Experience == 60,
                "El siguiente intervalo, EXP o contador son incorrectos.");
            p.Invulnerable = 1.2f; SnapshotValidation.Check(w.Snapshot());
        });
        test("Supervivencia: aceleración temporal visible, limitada y reversible", () =>
        {
            var w = World(); var p = w.AddPlayer("Humano")!; p.Invulnerable = 10000; Set(w, "_spawnClock", 10000f);
            var enemy = Spawn(w); enemy.Position = new(12, 0);
            var minion = ((IDictionary)Field(w, "_minions"))[enemy.Id]!;
            var clock = minion.GetType().GetField("SpeedClock")!;
            for (int i = 0; i < 80 && State(w).Minions.Single().SpeedBoostSeconds <= 0; i++) { clock.SetValue(minion, 0f); w.Step(); }
            var boosted = State(w).Minions.Single();
            Check(boosted.SpeedBoostSeconds is >= 2 and <= 4 && Math.Abs(enemy.Equipment.Speed - DefenseRules.MinionSpeed(MinionKind.Melee, 1) * 1.6f) < 0.001f,
                "El impulso no se aplica o no se replica.");
            clock.SetValue(minion, 10000f); Advance(w, 241);
            Check(State(w).Minions.Single().SpeedBoostSeconds == 0 && Math.Abs(enemy.Equipment.Speed - DefenseRules.MinionSpeed(MinionKind.Melee, 1)) < 0.001f, "La velocidad extra se hizo permanente.");
        });
        test("Supervivencia: persecución desde un sector lejano por pasillos", () =>
        {
            var w = World(); var p = w.AddPlayer("Humano")!; p.Position = new(48, 32); p.Invulnerable = 10000; Set(w, "_spawnClock", 10000f);
            var enemy = Spawn(w); enemy.Position = new(-48, -32);
            bool approached = false;
            for (int i = 0; i < 9000; i++)
            {
                w.Step(); Check(w.Map.Walkable(enemy.Position), "El perseguidor salió del pasillo.");
                if (V2.Distance(enemy.Position, p.Position) < 3) { approached = true; break; }
            }
            Check(approached, "El enemigo se quedó atascado en otro sector.");
        });
        test("Supervivencia: portales emparejados sin rebote, también para minions", () =>
        {
            var w = World(); var p = w.AddPlayer("Humano")!; Set(w, "_spawnClock", 10000f);
            var pair = w.Map.Teleports[0]; p.Position = pair.A; w.Step();
            Check(V2.Distance(p.Position, pair.B) < 0.01, "El jugador no cruzó.");
            Advance(w, 180); Check(V2.Distance(p.Position, pair.B) < 0.01, "El portal devolvió al jugador sin salir del círculo.");
            p.Position = V2.Zero; var enemy = Spawn(w); enemy.Position = pair.A; w.Step();
            Check(V2.Distance(enemy.Position, pair.B) < 0.2, "El minion no puede usar portales.");
        });
    }
}
