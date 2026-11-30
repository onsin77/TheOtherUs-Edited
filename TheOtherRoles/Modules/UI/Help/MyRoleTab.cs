#nullable enable

namespace TheOtherRoles.Modules.UI.Help;

public class MyRoleTab : HelpTab
{
    public override string TitleKey => "help.tab.myInfo";
    public override int Priority => 20;
    public override bool IsAvailable => PlayerControl.LocalPlayer?.PlayerData != null;

    public override bool UseScroll => true;

    private const int Columns = 5;
    private const float CellWidth = 1.42f;
    private const float CellHeight = 0.42f;
    private const float RowWidth = 7.0f;
    private const float BodyFontSize = 1.6f;

    private static string? selectedKey;

    private static RoleInfo[] Entries()
    {
        var data = PlayerControl.LocalPlayer?.PlayerData;
        if (data == null) return [];

        var result = new List<RoleInfo>();

        // Lite 的 PlayerData 存 RoleId 枚举，需经 RoleInfoById 换成 RoleInfo
        if (RoleInfo.RoleInfoById.TryGetValue(data.MainRole, out var main))
            result.Add(main);

        foreach (var modifierId in data.Modifiers ?? [])
            if (RoleInfo.RoleInfoById.TryGetValue(modifierId, out var modifier))
                result.Add(modifier);

        if (data.GhostRole is { } ghostId && RoleInfo.RoleInfoById.TryGetValue(ghostId, out var ghost))
            result.Add(ghost);

        return result.ToArray();
    }

    public override void Build(MetaScreen.MSDesigner designer)
    {
        var entries = Entries();
        if (entries.Length == 0)
        {
            designer.AddTopic(new MSString(designer.size.x, "help.myInfo.empty".Translate(),
                TextAlignmentOptions.Center, FontStyles.Normal));
            return;
        }

        var index = 0;
        if (!string.IsNullOrEmpty(selectedKey))
            for (var i = 0; i < entries.Length; i++)
                if (entries[i].nameKey == selectedKey) { index = i; break; }

        selectedKey = entries[index].nameKey;

        for (var row = 0; row * Columns < entries.Length; row++)
        {
            var cells = new List<MetaContent>();
            for (var col = 0; col < Columns && row * Columns + col < entries.Length; col++)
            {
                var captured = row * Columns + col;
                var info = entries[captured];

                cells.Add(new MSButton(CellWidth, CellHeight, Cs(info.color, info.Name), FontStyles.Bold, () =>
                {
                    selectedKey = entries[captured].nameKey;
                    HelpScreen.Refresh();
                }, captured == index ? Color.yellow : Color.white));
            }
            designer.AddTopic(cells.ToArray());
        }

        designer.CustomUse(0.14f);
        AppendDetail(designer, entries[index]);
    }

    private static void AppendDetail(MetaScreen.MSDesigner designer, RoleInfo role)
    {
        var title = Cs(role.color, role.Name) + "   "
            + Cs(HelpScreen.TeamColorOf(role.roleType), "<size=62%>" + HelpScreen.TeamLabelOf(role.roleType) + "</size>");
        designer.AddTopic(new MSString(RowWidth, title, 2.2f, 1.7f, TextAlignmentOptions.Left, FontStyles.Bold));
        designer.CustomUse(0.06f);

        AppendSection(designer, "help.roles.detail.short", role.ShortDescription);
        AppendSection(designer, "help.roles.detail.full", role.FullDescription);
        AppendSection(designer, "help.roles.detail.intro", role.IntroDescription);
        HelpScreen.AppendRoleOptions(designer, role);
    }

    private static void AppendSection(MetaScreen.MSDesigner designer, string titleKey, string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return;

        designer.AddTopic(new MSString(RowWidth, titleKey.Translate(),
            1.8f, 1.4f, TextAlignmentOptions.Left, FontStyles.Bold));
        designer.CustomUse(0.02f);

        foreach (var line in MSMultiString.WrapText(RowWidth, BodyFontSize, body))
            designer.AddTopic(new MSMultiString(RowWidth, BodyFontSize, line,
                TextAlignmentOptions.Left, FontStyles.Normal));

        designer.CustomUse(0.1f);
    }
}
