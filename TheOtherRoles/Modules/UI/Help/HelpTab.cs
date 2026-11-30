#nullable enable

namespace TheOtherRoles.Modules.UI.Help;

public abstract class HelpTab
{
    public abstract string TitleKey { get; }

    public virtual int Priority => 100;

    public virtual bool IsAvailable => true;

    public virtual bool UseScroll => false;

    public virtual void BuildHeader(MetaScreen.MSDesigner designer) { }

    public virtual float HeaderAreaHeight => 0f;

    public abstract void Build(MetaScreen.MSDesigner designer);

    public string Title => TitleKey.Translate();
}

public static class HelpTabRegistry
{
    private static readonly List<HelpTab> _tabs = new();

    public static IEnumerable<HelpTab> AvailableTabs =>
        _tabs.Where(t => t.IsAvailable).OrderBy(t => t.Priority);

    public static void Register(HelpTab tab)
    {
        if (_tabs.Any(t => t.GetType() == tab.GetType())) return;
        _tabs.Add(tab);
    }

    public static void RegisterAll(params HelpTab[] tabs)
    {
        foreach (var tab in tabs) Register(tab);
    }

    public static void Clear() => _tabs.Clear();
}
