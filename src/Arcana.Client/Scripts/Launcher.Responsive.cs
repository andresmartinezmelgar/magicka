using Godot;
using Arcana.Core;

namespace Arcana.Client;

public partial class Launcher
{
    private void UpdateResponsiveMenu()
    {
        float viewportWidth = GetViewport().GetVisibleRect().Size.X;
        float available = Math.Max(280, viewportWidth - (Ui.IsMobile ? 55 : 120));
        if (_optionAPrimaryActions is GridContainer primary)
            primary.Columns = ResponsiveLayout.Columns(available, 220, 2, 12);
        float scrollWidth = available - Ui.ScrollBarThickness;
        if (_optionASettingsGrid != null)
        {
            _optionASettingsGrid.Columns = ResponsiveLayout.Columns(scrollWidth, 415, 2, Ui.IsMobile ? 10 : 18);
        }
    }

    private static StyleBoxFlat WidePanel()
    {
        var box = Ui.Panel(new Color("081629"), 12, new Color("2878a2"));
        box.ContentMarginLeft = box.ContentMarginRight = Ui.IsMobile ? 10 : 16;
        box.ContentMarginTop = box.ContentMarginBottom = Ui.IsMobile ? 7 : 12;
        return box;
    }

    private static StyleBoxFlat CompactCard()
    {
        var box = Ui.Panel(new Color("0c2038"), 9, new Color("2a6085"));
        box.ContentMarginLeft = box.ContentMarginRight = Ui.IsMobile ? 10 : 16;
        box.ContentMarginTop = box.ContentMarginBottom = 8;
        return box;
    }
}
