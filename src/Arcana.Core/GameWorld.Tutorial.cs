namespace Arcana.Core;

public enum TutorialChapter { Basics, Duel, Arena, Warfare, Survival, Inventory, Completed }

public sealed partial class GameWorld
{
    private bool _tutorialFirstWave;
    private TutorialChannelContact? _tutorialChannelContact;

    // Solo existe mientras se practica un hechizo canalizado. Cuenta contactos reales
    // de la simulación (60 Hz), nunca daño persistente, tiempo de render ni tiempo de espera.
    private sealed class TutorialChannelContact(int player, int target, Element[] elements)
    {
        private long _lastTick = -1;
        private SpellRecipe? _recipe;
        private int _ticks;

        public void Record(long tick, int owner, int victim, SpellRecipe spell)
        {
            if (_ticks >= TutorialScenario.SustainedContactTicks || owner != player || victim != target ||
                (elements.Length == 0 ? spell.Healing || SpellBalance.Damage(spell) <= 0 : !elements.All(spell.Has))) return;
            if (tick == _lastTick && ReferenceEquals(spell, _recipe)) return;
            _ticks = tick == _lastTick + 1 && ReferenceEquals(spell, _recipe) ? _ticks + 1 : 1;
            _lastTick = tick; _recipe = spell;
        }

        // Una vez alcanzados los 90 ticks, el logro no depende de que coincida con
        // un fotograma de la UI ni de que el jugador siga pulsando después del mínimo.
        public int Ticks(long tick, SpellRecipe? channel) =>
            _ticks >= TutorialScenario.SustainedContactTicks || tick == _lastTick && ReferenceEquals(channel, _recipe) ? _ticks : 0;
    }

    private void RecordTutorialChannelContact(Wizard target, SpellRecipe spell, Wizard? attacker)
    {
        if (_tutorialChannelContact == null || attacker == null || !ReferenceEquals(attacker.Channel, spell) ||
            target.Invulnerable > 0 || !target.Alive ||
            (spell.Healing ? !Allied(attacker, target) : !Hostile(attacker, target))) return;
        _tutorialChannelContact.Record(Tick, attacker.Id, target.Id, spell);
    }

    /// <summary>Partidas locales preparadas para practicar con las reglas de combate y equipo del juego.</summary>
    public sealed class TutorialScenario
    {
        public TutorialChapter Chapter { get; }
        public GameWorld World { get; }
        public Wizard Player { get; }
        public Wizard? Target { get; private set; }
        public Wizard? Ally { get; private set; }
        public string TrainingWeaponId { get; } = "";
        public static V2 MovementStart => new(-7, 0);
        public static V2 MovementGoal => new(-2, 0);
        public const int SustainedContactTicks = 90; // 1,5 segundos de simulación.
        public float SustainedContactProgress => Math.Clamp(
            (World._tutorialChannelContact?.Ticks(World.Tick, Player.Channel) ?? 0) / (float)SustainedContactTicks, 0, 1);
        public bool SustainedContactComplete => SustainedContactProgress >= 1;

        public void ConfigureSustainedContact(Wizard? target, Element[]? elements = null)
        {
            World._tutorialChannelContact = target == null ? null : new(Player.Id, target.Id, elements ?? []);
            if (Chapter == TutorialChapter.Survival && target != null)
            {
                // El enemigo de la primera oleada debe resistir la práctica incluso
                // con ataques de tres cargas. La lección final vuelve a crearlo normal.
                target.MaxHealth = Math.Max(target.MaxHealth, 1200);
                target.Health = target.MaxHealth;
            }
        }

        public TutorialScenario(TutorialChapter chapter, string name)
        {
            Chapter = chapter;
            var mode = chapter switch
            {
                TutorialChapter.Arena => GameMode.Arena,
                TutorialChapter.Basics => GameMode.Warfare,
                TutorialChapter.Duel => GameMode.Duel,
                TutorialChapter.Warfare => GameMode.Warfare,
                TutorialChapter.Survival or TutorialChapter.Inventory => GameMode.Defense,
                _ => throw new ArgumentOutOfRangeException(nameof(chapter))
            };
            bool defense = mode == GameMode.Defense;
            World = new(new WorldOptions
            {
                Mode = mode, Map = defense ? ArenaMapId.Bastion : ArenaMapId.Classic,
                SurvivalMap = defense ? SurvivalMapSpec.Legacy : null,
                MaxPlayers = chapter is TutorialChapter.Arena or TutorialChapter.Basics ? 3 : 2,
                ScoreLimit = chapter == TutorialChapter.Duel ? 1 : chapter == TutorialChapter.Arena ? 2 : 15,
                Tickets = chapter == TutorialChapter.Basics ? 1000 : 75, FriendlyFire = false, Seed = 73
            });
            Player = World.AddPlayer(name, 0)!;
            Player.Invulnerable = 0;
            switch (chapter)
            {
                case TutorialChapter.Basics:
                    Target = World.AddPlayer("Rival de práctica", 1)!;
                    Ally = World.AddPlayer("Aliado de práctica", 0)!;
                    ResetExercise();
                    Player.Position = MovementStart;
                    break;
                case TutorialChapter.Duel:
                    Player.Position = new(-3, 0);
                    Target = Rival("Rival de duelo", new(3, 0));
                    break;
                case TutorialChapter.Arena:
                    Player.Position = new(-3, 0);
                    Target = Rival("Rival 1", new(2, -3));
                    Rival("Rival 2", new(2, 3));
                    break;
                case TutorialChapter.Warfare:
                    Player.Position = new(-5, 0);
                    break;
                case TutorialChapter.Survival:
                    World._tutorialFirstWave = true;
                    PrepareFirstWave();
                    break;
                case TutorialChapter.Inventory:
                    World._spawnClock = 180;
                    var random = new Random(73);
                    foreach (var slot in Enum.GetValues<EquipmentSlot>())
                        World.GrantDefenseItem(Player, EquipmentCatalogue.Generate(random, tier: ItemTier.Silver, slot: slot));
                    var weapon = EquipmentCatalogue.Generate(random, tier: ItemTier.Gold, slot: EquipmentSlot.Weapon) with
                    {
                        Bonuses = [new(EquipmentStat.FirePower, 0.18f, 0.3f, 0.18f)]
                    };
                    TrainingWeaponId = weapon.Id;
                    World.GrantDefenseItem(Player, weapon);
                    World._defenders[Player.Id].Favorites.Add(weapon.Id);
                    break;
            }
        }

        // Vista congelada con equipo de ejemplo. No se asigna a una sesión ni se avanza el reloj.
        public static TutorialScenario CreateSurvivalOverview()
        {
            var scenario = new TutorialScenario(TutorialChapter.Survival, "Mago de ejemplo");
            var random = new Random(86);
            foreach (var slot in Enum.GetValues<EquipmentSlot>())
                scenario.World.GrantDefenseItem(scenario.Player,
                    EquipmentCatalogue.Generate(random, tier: ItemTier.Gold, slot: slot));
            scenario.World._defenders[scenario.Player.Id].Gold = 1000;
            scenario.World.AddPlayer("Aliado de ejemplo", 0, bot: true);
            scenario.World._events.Clear();
            return scenario;
        }

        private Wizard Rival(string name, V2 position)
        {
            var rival = World.AddPlayer(name, 1)!;
            rival.Position = position; rival.Health = rival.MaxHealth = 240; rival.Invulnerable = 0;
            return rival;
        }

        public void PrepareFirstWave()
        {
            if (Chapter != TutorialChapter.Survival) return;
            World._tutorialChannelContact = null;
            if (Target != null && World._minions.TryGetValue(Target.Id, out var previous)) World.RetireDefenseMinion(previous);
            World._projectiles.Clear(); World._fields.Clear(); World._walls.Clear(); World._beams.Clear();
            Player.Position = World.Map.Spawn(0, Player.Id % 4);
            World.Respawn(Player);
            Player.Invulnerable = 0;
            var start = Player.Position;
            // El mapa de práctica es fijo y la sala central deja cuatro trayectorias cortas para el ejercicio.
            V2[] directions = [new(1, 0), new(0, 1), new(-1, 0), new(0, -1)];
            var position = directions.Select(direction => start + direction * 4).First(at => World.Map.ClearPath(start, at));
            var enemy = World.SpawnDefenseMinion(MinionKind.Melee, position);
            enemy.Attack = 1;
            Target = enemy.Body;
        }

        public void ResetExercise(bool injured = false, bool injuredAlly = false)
        {
            if (Chapter != TutorialChapter.Basics || Target is not { } target) return;
            World._tutorialChannelContact = null;
            World.ResetMatch();
            World._events.Clear(); World._beams.Clear();
            Player.Position = MovementGoal; Player.Facing = new(1, 0); Player.Invulnerable = 0;
            target.Position = new(3, 0); target.Invulnerable = 0;
            if (Ally is { } ally)
            {
                // Fuera de la línea de tiro salvo cuando es el objetivo de la práctica.
                ally.Position = injuredAlly ? new(3, 0) : new(-9, 5);
                ally.Invulnerable = 0;
                if (injuredAlly)
                {
                    target.Position = new(8, 4);
                    ally.Health = ally.MaxHealth / 2;
                }
            }
            if (injured) Player.Health = Player.MaxHealth / 2;
        }
    }
}
