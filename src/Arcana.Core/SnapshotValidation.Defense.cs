namespace Arcana.Core;

public static partial class SnapshotValidation
{
    private static void CheckDefense(WorldSnapshot state)
    {
        if (state.Mode != GameMode.Defense) { if (state.Defense != null) Invalid(); return; }
        var d = state.Defense;
        if (d == null || !Enum.IsDefined(d.SurvivalDifficulty) || state.Map != ArenaMapId.Bastion || !double.IsFinite(d.Elapsed) ||
            d.Elapsed < 0 || d.Elapsed > state.Time + 0.1 || d.Difficulty < 1 ||
            !Size(d.NextBossIn, 180.01f) || d.BossesKilled < 0 || d.BossesKilled > d.TotalKills ||
            d.ColossusMomentumSeconds < 0 || d.ColossusMomentumSeconds > DefenseRules.ColossusMomentumDuration ||
            d.HumanCount != state.Players.Count(p => !p.Bot) || d.Paused && (d.HumanCount != 1 || state.MatchEnded) || d.TotalKills < 0 ||
            d.Minions is not { Length: <= DefenseRules.MaxMinions } || d.Drops is not { Length: <= DefenseRules.MaxDrops } ||
            d.Bestiary == null || d.Bestiary.Length > DefenseRules.MinionTypeCount ||
            d.MinionLimit is < 1 or > DefenseRules.MaxMinions || d.PerformanceLimit is < DefensePerformanceBudget.MinimumLimit or > DefenseRules.MaxMinions ||
            d.Defenders == null || d.Defenders.Length != state.Players.Length || state.Players.Length > DefenseRules.MaxDefenders ||
            state.Players.Any(p => p.Team != 0)) Invalid();
        if (d!.Minions!.Count(m => m != null && m.SpecialAbility != DefenseSpecialAbility.None) > DefenseRules.SpecialLimit(d.Difficulty)) Invalid();
        var map = ArenaMap.Get(state);
        var kinds = new HashSet<MinionKind>();
        long discoveredKills = 0;
        foreach (var enemy in d!.Bestiary!)
        {
            if (enemy == null || !Enum.IsDefined(enemy.Kind) || !kinds.Add(enemy.Kind) || enemy.Difficulty < 1 ||
                enemy.Difficulty > d.Difficulty || enemy.Spawned < 1 || enemy.Killed < 0 || enemy.Killed > enemy.Spawned ||
                !NonNegative([enemy.MaxHealth, enemy.Attack, enemy.AttackMaximum, enemy.AttackInterval, enemy.Speed, enemy.Range]) ||
                enemy.MaxHealth <= 0 || enemy.AttackMaximum < enemy.Attack || enemy.AttackInterval <= 0 || enemy.Speed <= 0 || enemy.Range <= 0) Invalid();
            discoveredKills += enemy!.Killed;
        }
        if (discoveredKills != d.TotalKills || d.Minions!.Any(m => m == null || !kinds.Contains(m.Kind))) Invalid();
        var ids = new HashSet<int>();
        foreach (var m in d!.Minions!)
            if (m == null || m.Id < 1000 || !ids.Add(m.Id) || !Enum.IsDefined(m.Kind) ||
                !Position(map, m.Position) || !Direction(m.Facing) || !NonNegative([m.Health, m.MaxHealth, m.Wet, m.Burning, m.Chill, m.Frozen, m.Shield, m.ShieldMax]) ||
                !Enum.IsDefined(m.SpecialAbility) || !Size(m.FrontalShieldSeconds, DefenseRules.SpecialShieldDuration) ||
                m.SpecialAbility != DefenseSpecialAbility.FrontalShield && m.FrontalShieldSeconds != 0 ||
                m.Shield > m.ShieldMax || m.FocusTargetId != 0 && !state.Players.Any(p => p.Id == m.FocusTargetId) ||
                m.WaterSlowed && m.Wet <= 0 || m.Stunned && m.Casting ||
                (m.Kind == MinionKind.Prism ? m.VulnerableElement == null || !DefenseRules.ValidPrismElement(m.VulnerableElement.Value) : m.VulnerableElement != null) ||
                !Size(m.SpeedBoostSeconds, 4.01f) || !Size(m.AttackWarningSeconds, DefenseRules.AttackWindup(m.Kind) + 0.01f) ||
                m.Health <= 0 || m.Health > m.MaxHealth || !Elements(m.Elements)) Invalid();
        ids.Clear();
        foreach (var p in d.Defenders!)
        {
            if (p == null || !ids.Add(p.PlayerId) ||
                !state.Players.Any(w => w.Id == p.PlayerId && (!p.BotInventoryAvailable || w.Bot)) || p.Level is < 1 or > 100 ||
                p.Experience < 0 || p.Experience >= DefenseRules.ExperienceForLevel(p.Level) || p.NextLevelExperience != DefenseRules.ExperienceForLevel(p.Level) ||
                p.Gold is < 0 or > 100000000 || p.Kills < 0 || p.Deaths is < 0 or > DefenseRules.PlayerLives || !double.IsFinite(p.ActiveSeconds) ||
                p.ActiveSeconds < 0 || p.ActiveSeconds > state.Time + 0.1 || p.Auras == null || p.Auras.Length != DefenseRules.AuraCount ||
                p.Auras.Any(a => a is < 0 or > DefenseRules.MaxAuraLevel) || p.Items is not { Length: <= DefenseRules.InventoryLimit } ||
                p.Favorites is not { Length: <= DefenseRules.InventoryLimit } || p.Favorites.Distinct().Count() != p.Favorites.Length ||
                p.Favorites.Any(id => !p.Items.Any(i => i?.Item?.Id == id)) || p.AutoSold < 0 ||
                p.EquipmentSetup is not { Valid: true } || p.EquipmentSetup.Enabled && !p.EquipmentSetupInitialized ||
                p.ManualEquipmentSlots is not { Length: <= 6 } || p.ManualEquipmentSlots.Any(s => !Enum.IsDefined(s)) ||
                p.ManualEquipmentSlots.Distinct().Count() != p.ManualEquipmentSlots.Length ||
                !p.EquipmentSetup.Enabled && p.ManualEquipmentSlots.Length > 0 ||
                p.AutoSellStyles == null || p.AutoSellStyles.Length > EquipmentStyle.Limit || p.AutoSellStyles.Any(s => !s.Valid) ||
                p.AutoSellStyles.Distinct().Count() != p.AutoSellStyles.Length ||
                p.AutoSellStyles.Any(s => s.Tier == ItemTier.Silver) ||
                p.AutoSellStyles.DistinctBy(s => s.Slot).Count() != p.AutoSellStyles.Length ||
                p.Passives is not { Length: 4 } || p.Passives.Any(a => a is < 0 or > DefenseRules.MaxPassiveLevel) ||
                p.PassiveCooldowns is not { Length: 4 } || p.PassiveCooldowns.Any(a => !Size(a, 16.01f)) ||
                !Size(p.BerserkerRemaining, DefenseRules.BerserkerDuration(DefenseRules.MaxPassiveLevel) + 0.01f) ||
                p.Modifiers == null || !GoldBonuses.Valid(p.Modifiers.ExtraGoldEvery, p.Modifiers.GoldBonusPercent) ||
                p.Modifiers.MagicRingFamily.HasValue && !Enum.IsDefined(p.Modifiers.MagicRingFamily.Value) || p.Modifiers.MagicRingLevel is < 0 or > 10 ||
                !NonNegative([p.DamageMultiplier, p.IncomingMultiplier, p.Regeneration, p.SpeedMultiplier]) ||
                !NonNegative([p.Modifiers.Power, p.Modifiers.Healing, p.Modifiers.Range, p.Modifiers.Incoming, p.Modifiers.Speed])) Invalid();
            var items = new HashSet<string>(); var slots = new HashSet<EquipmentSlot>();
            foreach (var item in p!.Items!)
                if (item == null || !EquipmentCatalogue.Valid(item.Item) || !items.Add(item.Item.Id) ||
                    item.Upgrades is < 0 or > 10 || item.Equipped && !slots.Add(item.Item.Slot)) Invalid();
        }
        ids.Clear();
        foreach (var drop in d.Drops!)
            if (drop == null || drop.Id <= 0 || !ids.Add(drop.Id) || !Position(map, drop.Position) || !Enum.IsDefined(drop.Kind) ||
                !Enum.IsDefined(drop.Buff) || drop.OwnerId != 0 && !state.Players.Any(p => p.Id == drop.OwnerId) ||
                drop.Gold < 0 || drop.Gold > (drop.SpecialReward ? DefenseRules.MaximumDropGold : 208) ||
                drop.SpecialReward && (drop.Kind != DefenseDropKind.Gold || drop.Gold % DefenseRules.SpecialGoldMultiplier != 0) || !Tier(drop.Tier) || drop.Slot.HasValue && !Enum.IsDefined(drop.Slot.Value) ||
                drop.Family is { } family && (drop.Kind != DefenseDropKind.Equipment || !Enum.IsDefined(family)) ||
                drop.Kind == DefenseDropKind.Equipment && (!drop.Slot.HasValue || !drop.Tier.HasValue)) Invalid();
    }
}
