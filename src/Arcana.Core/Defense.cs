namespace Arcana.Core;

public enum DefenseFlow { Continuous = 1 }
public enum MinionKind { Melee, Archer, Mage, Captain, Tank, Boss, Runner, Brute, Bomber, Shaman, Warlock, Cryomancer, Sentinel, Prism, Oracle }
public enum DefenseDropKind { Gold, Equipment, Relic }
public enum DefenseAura { Fire, Lightning, Regeneration, Arcane, Water }
public enum DefensePassive { Meteor, Berserker, FrostNova, ChainLightning }
internal enum CombatantRole { Player, Minion }

/// <summary>Reglas de la versión experimental. No alteran el catálogo ni el equilibrio PvP.</summary>
public static partial class DefenseRules
{
    public const int MaxDefenders = 4, MaxMinions = 192, MaxDrops = 96, InventoryLimit = 24;
    public const int SupplyCost = 50;
    public const int SurvivalUpgradePriceMultiplier = 3;
    private static ReadOnlySpan<int> SurvivalAuraPrices => [40, 60, 90, 130, 190, 270, 380, 520, 700, 920];
    private static ReadOnlySpan<int> SurvivalPassivePrices => [80, 130, 210, 330, 500];
    // Multiplicadores en medios: abaratan el tramo inicial y reservan el coste fuerte para el final.
    private static ReadOnlySpan<int> SurvivalUpgradeWeights => [2, 3, 5, 7, 10, 14, 19, 25, 32, 40];
    public static string InventoryFullNotice => $"Con el inventario lleno ({InventoryLimit}/{InventoryLimit}), las piezas nuevas se convierten en oro aunque desactives la venta automática.";
    public const int PlayerLives = 2;
    public static readonly int MinionTypeCount = Enum.GetValues<MinionKind>().Length;
    public const float SafeRadius = 16, DropLifetime = 75, RewardInterval = 300;
    public const float SpeedBoostMultiplier = 1.6f;
    public static float BossInterval(Random random, bool first) => (first ? 120 : 90) + (float)random.NextDouble() * 60;
    public const int RewardLimit = 4, MaxAuraLevel = 10, MaxPassiveLevel = 5;
    public static readonly int AuraCount = Enum.GetValues<DefenseAura>().Length;
    public const float WaterAuraWetSeconds = 2;
    // Moderate permanent improvement; subsequent personal shields and existing active
    // shields scale in the same way. Never amplifies PvP equipment.
    public static float ShieldLevelMultiplier(int level) =>
        1f + Math.Min(0.35f, Math.Max(0, level - 1) * 0.0125f);
    public const float CommanderSurgeSeconds = 13, CommanderSurgeCooldown = 50;
    public const int CommanderSurgeBonus = 112;
    public static int SurgeLimit(int stage, int party) =>
        Math.Min(MaxMinions, SpawnLimit(stage, party) + CommanderSurgeBonus);
    public const int GoldDropChance = 35, EquipmentDropChance = 6;
    public const float RelicDropChance = 1f;
    public const float ArrowPower = 0.4f, MagePower = 0.42f;
    public const float FreezeRecoverySeconds = 3;
    public static float MinionMeleeAttack(MinionKind kind) => kind switch
    { MinionKind.Boss => 280, MinionKind.Tank => 110, MinionKind.Captain => 95, MinionKind.Runner => 32,
        MinionKind.Brute => 180, MinionKind.Bomber => 260, MinionKind.Shaman => 30, MinionKind.Sentinel => 160, MinionKind.Warlock => 65, MinionKind.Cryomancer => 55, _ => 48 };
    public static float MinionRange(MinionKind kind) => kind switch
    { MinionKind.Oracle => OracleAttackRange, MinionKind.Archer or MinionKind.Mage or MinionKind.Warlock or MinionKind.Cryomancer => 10, MinionKind.Boss => 5.0f, MinionKind.Captain => 3.4f, MinionKind.Sentinel => 3.8f, MinionKind.Brute or MinionKind.Bomber => 2, _ => 1.4f };
    public static float AreaAttackRadius(MinionKind kind) => kind switch
    { MinionKind.Brute => 2.8f, MinionKind.Bomber => 3.2f, MinionKind.Captain => 3.4f,
        MinionKind.Sentinel => 3.8f, MinionKind.Boss => 5.0f, _ => 0 };
    public static float AttackWindup(MinionKind kind) => kind switch
    { MinionKind.Brute => 0.9f, MinionKind.Bomber => 1.1f, MinionKind.Captain => 1.05f,
        MinionKind.Sentinel => 1.2f, MinionKind.Boss => 1.05f, _ => 0 };
    public const float ShamanHealInterval = 3, ShamanHealRadius = 8, ShamanHealAmount = 90;
    public static float MinionSpeed(MinionKind kind, int stage) =>
        (0.58f + Math.Min(0.27f, stage * 0.012f)) * (kind switch
        { MinionKind.Tank => 0.65f, MinionKind.Boss => 1.1f, MinionKind.Runner => 1.45f,
            MinionKind.Oracle => 1.15f, MinionKind.Prism => 1.12f,
            MinionKind.Brute => 0.6f, MinionKind.Bomber => 1.15f, MinionKind.Shaman => 0.85f, MinionKind.Sentinel => 0.72f, MinionKind.Warlock => 0.85f, MinionKind.Cryomancer => 0.95f, _ => 1 });
    public static float PartyPressure(int defenders) => 1 + (Math.Clamp(defenders, 1, MaxDefenders) - 1) * 0.3f;
    public static float PartyHealthMultiplier(MinionKind kind, int defenders) =>
        1 + (Math.Clamp(defenders, 1, MaxDefenders) - 1) * (kind == MinionKind.Boss ? .4f : .2f);
    public static float PartyDamageMultiplier(int defenders) => 1 + (Math.Clamp(defenders, 1, MaxDefenders) - 1) * .1f;
    public static float SpawnInterval(int stage, int defenders, double variation) =>
        (0.32f + (float)Math.Clamp(variation, 0, 1) * 0.16f) /
        ((1 + Math.Max(0, stage - 1) * 0.07f) * PartyPressure(defenders));
    public static int SpawnLimit(int stage, int defenders) => Math.Min(MaxMinions,
        24 + (Math.Clamp(defenders, 1, MaxDefenders) - 1) * 8 + Math.Max(0, stage - 1) * 8);
    public static int TimedDifficulty(double seconds) => 1 + (int)(Math.Max(0, seconds) / 90);
    public static float EnemyStrength(int stage)
    {
        int growth = Math.Clamp(stage - 1, 0, 60);
        return MathF.Min(1000, MathF.Pow(1.18f, Math.Min(4, growth)) * MathF.Pow(1.22f, Math.Max(0, growth - 4)));
    }
    public static float AttackDelay(int stage) => Math.Max(0.4f, 1.35f - Math.Max(0, stage - 1) * 0.035f);
    public static float AttackPause(MinionKind kind, int stage) => kind switch
    { MinionKind.Boss => Math.Max(0.3f, AttackDelay(stage) * 0.65f), MinionKind.Oracle => Math.Max(3.2f, AttackDelay(stage) * 3.5f), _ => AttackDelay(stage) };
    public static float MinionHealth(MinionKind kind, int stage, int party,
        SurvivalDifficulty difficulty = SurvivalDifficulty.Normal) => (kind switch
    { MinionKind.Boss => 4200, MinionKind.Tank => 1200, MinionKind.Captain => 700, MinionKind.Mage => 380, MinionKind.Archer => 260,
        MinionKind.Runner => 200, MinionKind.Brute => 1500, MinionKind.Bomber => 240, MinionKind.Shaman => 540, MinionKind.Sentinel => 1900, MinionKind.Warlock => 920, MinionKind.Cryomancer => 760, MinionKind.Prism => 640, MinionKind.Oracle => 1400, _ => 340 })
        * EnemyStrength(stage) * PartyHealthMultiplier(kind, party) * SurvivalDifficulties.HealthMultiplier(difficulty, stage);
    public static int PassiveCost(int level) => SurvivalPowerCost(level, SurvivalPassivePrices);
    public static float BerserkerDuration(int level) => 4 + level * 0.5f;
    public static float BerserkerPower(int level) => 1.4f + level * 0.1f;
    public static string PassiveName(DefensePassive passive) => passive switch
    { DefensePassive.Meteor => "Lluvia de meteoritos", DefensePassive.Berserker => "Berserker",
        DefensePassive.FrostNova => "Pulso glacial", _ => "Cadena de relámpagos" };
    public static string PassiveDescription(DefensePassive passive, int level) => passive switch
    {
        DefensePassive.Meteor => $"Cada 3 s: meteorito de {260 * level} daño base en 3 m. Busca enemigos a 16 m.",
        DefensePassive.Berserker => $"Cada 16 s en combate: +{(BerserkerPower(level) - 1) * 100:0}% daño y +15% velocidad durante {BerserkerDuration(level):0.#} s.",
        DefensePassive.FrostNova => $"Cada 5 s: {65 * level} daño base y ralentización a enemigos en 5 m.",
        _ => $"Cada 4 s: {140 * level} daño base a un máximo de {Math.Min(6, 2 + level)} enemigos a 10 m."
    };
    public static int AuraCost(int level) => SurvivalPowerCost(level, SurvivalAuraPrices);
    private static int SurvivalPowerCost(int level, ReadOnlySpan<int> prices)
    {
        if (level < 0 || level > prices.Length) throw new ArgumentException("Nivel de poder inválido.");
        // La interfaz consulta también el nivel máximo, aunque la compra ya esté bloqueada.
        return SurvivalUpgradePriceMultiplier * prices[Math.Min(level, prices.Length - 1)];
    }
    // Triplicar después del redondeo conserva exactamente el factor en cada nivel.
    // Los anillos de cuenta conservan UpgradeCost y su economía permanente.
    public static int SurvivalUpgradeCost(ItemTier tier, int upgrades)
    {
        if (upgrades is < 0 or >= ItemUpgradeLimit) throw new ArgumentException("Nivel de mejora inválido.");
        int basis = tier switch { ItemTier.Silver => 10, ItemTier.Gold => 15, ItemTier.Platinum => 20,
            ItemTier.Diamond => 30, ItemTier.Mythic => 40, _ => throw new ArgumentException("Calidad desconocida.") };
        // Redondeo al múltiplo de cinco más cercano, con mitades hacia arriba.
        return SurvivalUpgradePriceMultiplier * ((basis * SurvivalUpgradeWeights[upgrades] + 5) / 10 * 5);
    }
    public static int UpgradeCost(ItemTier tier, int upgrades)
    {
        if (upgrades is < 0 or >= ItemUpgradeLimit) throw new ArgumentException("Nivel de mejora inválido.");
        int basis = tier switch { ItemTier.Silver => 80, ItemTier.Gold => 120, ItemTier.Platinum => 180,
            ItemTier.Diamond => 260, ItemTier.Mythic => 400, _ => throw new ArgumentException("Calidad desconocida.") };
        return basis * (upgrades + 1) * (upgrades + 2) / 2;
    }
    public const int ItemUpgradeLimit = 10;
    public const float ItemUpgradeStep = 0.01f;
    public static int ExperienceForLevel(int level) => 60 + level * 40;
    public static float AuraRadius(int level) => level <= 0 ? 0 : 2.8f + level * 0.25f;
    public static string AuraName(DefenseAura aura) => aura switch
    { DefenseAura.Fire => "Aura de fuego", DefenseAura.Lightning => "Aura eléctrica", DefenseAura.Arcane => "Aura arcana",
        DefenseAura.Water => "Aura de agua", _ => "Aura de regeneración" };
    public static Element AuraElement(DefenseAura aura) => aura switch
    { DefenseAura.Fire => Element.Fire, DefenseAura.Lightning => Element.Lightning, DefenseAura.Arcane => Element.Arcane,
        DefenseAura.Water => Element.Water, _ => Element.Life };
    public static float AuraDamage(DefenseAura aura, int level) => Math.Max(0, level) *
        (aura == DefenseAura.Water ? 12 : aura == DefenseAura.Regeneration ? 0 : 24);
    public static string AuraDescription(DefenseAura aura, int level) => aura switch
    {
        DefenseAura.Regeneration => $"Recupera {10 * level} vida/s al portador y a sus aliados.",
        DefenseAura.Water => $"Inflige {AuraDamage(aura, level):0} daño de agua/s base y mantiene Mojado a los enemigos hasta {WaterAuraWetSeconds:0} s después de salir (modificable por equipo). Mojado aumenta el daño de rayo y facilita la congelación. Solo afecta a enemigos.",
        _ => $"Inflige {AuraDamage(aura, level):0} daño de {SpellCatalogue.Name([AuraElement(aura)]).ToLowerInvariant()}/s base a los enemigos."
    };
    public static string MinionName(MinionKind kind) => kind switch
    { MinionKind.Melee => "Minion", MinionKind.Archer => "Arquero", MinionKind.Mage => "Mago invasor", MinionKind.Tank => "Tanque", MinionKind.Boss => "Coloso",
        MinionKind.Runner => "Corredor", MinionKind.Brute => "Bruto", MinionKind.Bomber => "Detonador", MinionKind.Shaman => "Chamán", MinionKind.Warlock => "Conjurador ígneo", MinionKind.Cryomancer => "Tejedor glacial", MinionKind.Sentinel => "Guardián rúnico", MinionKind.Prism => "Prisma elemental", MinionKind.Oracle => "Oráculo de asedio", _ => "Comandante" };
    public static string Clock(double seconds) => $"{(int)Math.Max(0, seconds) / 60:00}:{(int)Math.Max(0, seconds) % 60:00}";
}

internal sealed class DefenseProgress
{
    public Wizard? CombatState;
    public int Level = 1, Experience, Gold, Kills, Deaths;
    public int GoldCoinRemainder, GoldPercentRemainder;
    public long ActiveTicks;
    public readonly Dictionary<string, long> BestiaryKills = new(StringComparer.Ordinal);
    public bool ShopOpen; // Cualquier pantalla que retira el control al jugador.
    public float AssistanceCooldown;
    public float AssistanceNavigationCooldown, AssistanceAttackSeconds;
    public V2 AssistanceGoal;
    public DefensePerformanceBudget Performance = new();
    public double LastPerformanceReport = -100;
    public float BerserkerRemaining;
    public readonly int[] Passives = new int[4];
    public readonly float[] PassiveCooldowns = new float[4];
    public double LastActivity = -100;
    public readonly List<EquipmentItem> Items = [];
    public readonly HashSet<string> Favorites = new(StringComparer.Ordinal);
    // Las piezas implicadas en cambios manuales quedan protegidas durante la partida.
    public readonly HashSet<string> EquippedItemHistory = new(StringComparer.Ordinal);
    public readonly HashSet<EquipmentStyle> AutoSellStyles = [];
    public int AutoSold;
    public SurvivalEquipmentSetup EquipmentSetup = new();
    public bool EquipmentSetupInitialized;
    public readonly HashSet<EquipmentSlot> ManualEquipmentSlots = [];
    public EquipmentLoadout Loadout = new();
    public readonly Dictionary<string, int> Upgrades = [];
    public readonly int[] Auras = new int[DefenseRules.AuraCount];
    public readonly int[] Buffs = new int[RelicBuffs.Count];
}

internal sealed class DefenseMinion(Wizard body, MinionKind kind, float strength)
{
    public readonly Wizard Body = body;
    public readonly MinionKind Kind = kind;
    public float Strength = strength;
    public int PartySize = 1;
    public DefenseSpecialAbility SpecialAbility;
    public float SpecialShieldSeconds, SpecialShieldCooldown;
    public float Attack = 1, ChannelTime, SpeedBoost, SpeedClock, NavigationClock, Windup, SupportCooldown = 3, ShieldCooldown;
    public float FocusTime, AuraRepairCooldown;
    public int FocusTargetId;
    public int SpellTurn;
    public V2 Navigation;
    public int NeighborhoodOrder;
}

internal sealed class DefenseDrop
{
    public int Id, OwnerId, Gold;
    public bool SpecialReward;
    public V2 Position;
    public DefenseDropKind Kind;
    public EquipmentItem? Item;
    public BuffKind Buff;
    public float Remaining = DefenseRules.DropLifetime;
}

public sealed record MinionSnapshot(int Id, MinionKind Kind, V2 Position, V2 Facing, float Health, float MaxHealth,
    float Wet, float Burning, float Chill, float Frozen, bool Casting, Element[] Elements, bool Empowered)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public DefenseSpecialAbility SpecialAbility { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public float FrontalShieldSeconds { get; init; }
    public float SpeedBoostSeconds { get; init; }
    public float AttackWarningSeconds { get; init; }
    public float Shield { get; init; }
    public float ShieldMax { get; init; }
    public Element? VulnerableElement { get; init; } = Kind == MinionKind.Prism ? Element.Fire : null;
    public int FocusTargetId { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ArcaneMarked { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Stunned { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool WaterSlowed { get; init; }
}
public sealed record DefenseEnemySnapshot(MinionKind Kind, int Difficulty, float MaxHealth, float Attack, float AttackMaximum,
    float AttackInterval, float Speed, float Range, int Spawned, int Killed);
public sealed record DefenseDropSnapshot(int Id, int OwnerId, V2 Position, DefenseDropKind Kind, int Gold,
    BuffKind Buff, EquipmentSlot? Slot, ItemTier? Tier)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool SpecialReward { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public EquipmentFamily? Family { get; init; }
}
public sealed record DefenseItemSnapshot(EquipmentItem Item, int Upgrades, bool Equipped);
public sealed record DefensePlayerSnapshot(int PlayerId, int Level, int Experience, int NextLevelExperience, int Gold,
    double ActiveSeconds, int Kills, int Deaths, int[] Auras, DefenseItemSnapshot[] Items, EquipmentModifiers Modifiers,
    float DamageMultiplier, float IncomingMultiplier, float Regeneration, float SpeedMultiplier,
    int[] Passives, float[] PassiveCooldowns, float BerserkerRemaining)
{
    public string[] Favorites { get; init; } = [];
    public EquipmentStyle[] AutoSellStyles { get; init; } = [];
    public int AutoSold { get; init; }
    public SurvivalEquipmentSetup EquipmentSetup { get; init; } = new();
    public bool EquipmentSetupInitialized { get; init; }
    public EquipmentSlot[] ManualEquipmentSlots { get; init; } = [];
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool BotInventoryAvailable { get; init; }
    public int LivesRemaining => Math.Max(0, DefenseRules.PlayerLives - Deaths);
}
public sealed record DefenseSnapshot(double Elapsed, int Difficulty,
    int TotalKills, MinionSnapshot[] Minions, DefenseDropSnapshot[] Drops, DefensePlayerSnapshot[] Defenders, bool Paused, int HumanCount)
{
    public SurvivalDifficulty SurvivalDifficulty { get; init; } = SurvivalDifficulty.Normal;
    public DefenseEnemySnapshot[] Bestiary { get; init; } = [];
    public float NextBossIn { get; init; }
    public int BossesKilled { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int ColossusMomentumSeconds { get; init; }
    public int MinionLimit { get; init; } = DefensePerformanceBudget.DefaultLimit;
    public int PerformanceLimit { get; init; } = DefensePerformanceBudget.DefaultLimit;
}

public static class DefenseVisibility
{
    /// <summary>Replica el inventario propio y el de los bots aliados. El botín asignado solo se envía a su destinatario.</summary>
    public static WorldSnapshot ForPlayer(WorldSnapshot state, int playerId)
    {
        if (state.Defense is not { } defense) return state;
        var recipient = state.Players.FirstOrDefault(p => p.Id == playerId);
        return state with
        {
            Defense = defense with
            {
                Defenders = defense.Defenders.Select(p => p.PlayerId == playerId ||
                    recipient is { Bot: false } && p.BotInventoryAvailable &&
                    state.Players.Any(bot => bot.Id == p.PlayerId && bot.Bot && bot.Team == recipient.Team)
                    ? p : p with
                    {
                        Items = [], Favorites = [], AutoSellStyles = [], EquipmentSetup = new(),
                        EquipmentSetupInitialized = false, ManualEquipmentSlots = [], BotInventoryAvailable = false
                    }).ToArray(),
                Drops = defense.Drops.Where(p => p.OwnerId == 0 || p.OwnerId == playerId).ToArray()
            }
        };
    }
}
