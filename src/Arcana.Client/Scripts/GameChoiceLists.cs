using Arcana.Core;
using Godot;

namespace Arcana.Client;

internal static class GameChoiceLists
{
    internal static bool Apply(OptionButton modes, OptionButton maps, GameAvailability policy, bool favorMap = false)
    {
        var mode = modes.Selected >= 0 ? (GameMode)modes.GetSelectedId() : GameMode.Warfare;
        var map = maps.Selected >= 0 ? (ArenaMapId)maps.GetSelectedId() : ArenaMapId.Classic;
        var allMaps = Enum.GetValues<ArenaMapId>().Where(m => !policy.DisabledMaps.Contains(m) &&
            !ArenaMap.Get(m).IsPractice).ToArray();
        var allModes = Enum.GetValues<GameMode>().Where(m => !policy.DisabledModes.Contains(m) &&
            allMaps.Any(a => ArenaMap.Get(a).SupportsMode(m))).ToArray();
        if (favorMap && allMaps.Contains(map) && !ArenaMap.Get(map).SupportsMode(mode))
            mode = allModes.FirstOrDefault(m => ArenaMap.Get(map).SupportsMode(m), GameMode.Warfare);
        if (!allModes.Contains(mode)) mode = allModes.FirstOrDefault(GameMode.Warfare);
        modes.Clear();
        foreach (var value in allModes) modes.AddItem(Ui.ModeName(value), (int)value);
        if (modes.ItemCount > 0) modes.Select(Math.Max(0, modes.GetItemIndex((int)mode)));
        maps.Clear();
        foreach (var value in allMaps.Where(m => ArenaMap.Get(m).SupportsMode(mode)))
            maps.AddItem(ArenaMap.Get(value).Name, (int)value);
        if (maps.ItemCount > 0) maps.Select(Math.Max(0, maps.GetItemIndex((int)map)));
        return modes.ItemCount > 0 && maps.ItemCount > 0 && policy.OnlineEnabled;
    }
    internal static OptionButton BotDifficultyChoice(string name)
    {
        var result = new ScrollOptionButton { Name = name, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new(0, Ui.IsMobile ? 55 : 45), FitToLongestItem = false, ClipText = true,
            TooltipText = "Cambia cómo reaccionan y combaten los magos controlados por la IA." };
        foreach (var level in new[] { BotDifficulty.Easy, BotDifficulty.Normal, BotDifficulty.Hard })
            result.AddItem(BotDifficulties.Name(level), (int)level);
        result.Select(result.GetItemIndex((int)BotDifficulty.Normal));
        Ui.TouchTarget(result); return result;
    }

    internal static OptionButton DifficultyChoice(string name)
    {
        var result = new ScrollOptionButton { Name = name, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new(0, 45), FitToLongestItem = false, ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            TooltipText = "Multiplica la vida y el daño de todos los enemigos de esta partida." };
        foreach (var level in SurvivalDifficulties.Ordered)
            result.AddItem(SurvivalDifficulties.Description(level), (int)level);
        result.Select(result.GetItemIndex((int)SurvivalDifficulty.Normal));
        Ui.TouchTarget(result); return result;
    }
}
