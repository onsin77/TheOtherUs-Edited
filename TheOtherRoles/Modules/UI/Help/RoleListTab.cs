#nullable enable

namespace TheOtherRoles.Modules.UI.Help;

public class RoleListTab : HelpTab
{
    public override string TitleKey => "help.tab.roles";
    public override int Priority => 10;

    private const int Columns = 5;
    private const int RowsPerPage = 5;
    private const float CellWidth = 1.42f;
    private const float CellHeight = 0.42f;

    private enum EnabledFilter { All, Enabled, Disabled }

    private static readonly Color OnColor = Color.yellow;
    private static readonly Color OffColor = new(0.55f, 0.55f, 0.55f);

    private static RoleType? filterTeam;
    private static EnabledFilter filterEnabled = EnabledFilter.Enabled;
    private static int page;

    private static readonly RoleType[] TeamOrder =
        [RoleType.Impostor, RoleType.Neutral, RoleType.Crewmate, RoleType.Modifier, RoleType.Ghost];

    public override void Build(MetaScreen.MSDesigner designer)
    {
        BuildTeamBar(designer);
        BuildStateBar(designer);

        var roles = FilteredRoles().ToArray();
        if (roles.Length == 0)
        {
            designer.AddTopic(new MSString(designer.size.x, "help.roles.empty".Translate(),
                TextAlignmentOptions.Center, FontStyles.Normal));
            return;
        }

        var totalPages = (roles.Length + RowsPerPage * Columns - 1) / (RowsPerPage * Columns);
        if (page >= totalPages) page = totalPages - 1;
        if (page < 0) page = 0;

        var perPage = RowsPerPage * Columns;

        var pageRoles = roles.Skip(page * RowsPerPage * Columns).Take(RowsPerPage * Columns).ToArray();
        for (var row = 0; row * Columns < pageRoles.Length; row++)
        {
            var cells = new List<MetaContent>();
            foreach (var role in pageRoles.Skip(row * Columns).Take(Columns))
            {
                var captured = role;
                cells.Add(new MSButton(CellWidth, CellHeight, Cs(role.color, role.Name),
                    FontStyles.Bold,
                    () => HelpScreen.ShowRoleDetail(captured),
                    Color.white));
            }
            designer.AddTopic(cells.ToArray());
        }

        var startIndex = page * perPage + 1;
        var endIndex = Mathf.Min(startIndex + perPage - 1, roles.Length);

        var rowTop = designer.CurrentOrigin.y;

        MetaContent prev = page > 0
            ? new MSButton(0.42f, 0.42f, "<", FontStyles.Bold, () => { page--; HelpScreen.Refresh(); })
            : new MSMargin(0.52f);

        MetaContent next = page < totalPages - 1
            ? new MSButton(0.42f, 0.42f, ">", FontStyles.Bold, () => { page++; HelpScreen.Refresh(); })
            : new MSMargin(0.52f);

        var pageText = new MSString(0.9f,
            $"<size=78%>{page + 1}</size><color=#8A8A8A><size=62%> / {totalPages}</size></color>",
            TextAlignmentOptions.Center, FontStyles.Bold);

        designer.AddTopic(prev, pageText, next);

        var rangeText = new MSString(1.7f,
            $"<color=#8A8A8A><size=62%>{startIndex}-{endIndex} / {roles.Length}</size></color>",
            TextAlignmentOptions.Left, FontStyles.Normal);
        designer.AddAbsolute(rangeText,
            new Vector2(-designer.size.x * 0.5f + 0.2f, designer.size.y - rowTop + 0.42f));
    }

    private static void BuildTeamBar(MetaScreen.MSDesigner designer)
    {
        var contents = new List<MetaContent>
        {
            new MSButton(0.82f, 0.3f, "help.roles.filter.all".Translate(), FontStyles.Normal,
                () => { filterTeam = null; page = 0; HelpScreen.Refresh(); },
                filterTeam == null ? OnColor : OffColor)
        };

        foreach (var team in TeamOrder)
        {
            var captured = team;
            contents.Add(new MSButton(0.82f, 0.3f, TeamLabelKey(team).Translate(), FontStyles.Normal,
                () => { filterTeam = captured; page = 0; HelpScreen.Refresh(); },
                filterTeam == team ? OnColor : OffColor));
        }

        designer.AddTopic(contents.ToArray());
        designer.CustomUse(0.04f);
    }

    private static void BuildStateBar(MetaScreen.MSDesigner designer)
    {
        var states = new (EnabledFilter state, string key)[]
        {
            (EnabledFilter.All, "help.roles.state.all"),
            (EnabledFilter.Enabled, "help.roles.state.enabled"),
            (EnabledFilter.Disabled, "help.roles.state.disabled"),
        };

        var contents = new List<MetaContent>();
        foreach (var (state, key) in states)
        {
            var captured = state;
            contents.Add(new MSButton(1.1f, 0.3f, key.Translate(), FontStyles.Normal,
                () => { filterEnabled = captured; page = 0; HelpScreen.Refresh(); },
                filterEnabled == state ? OnColor : OffColor));
        }

        designer.AddTopic(contents.ToArray());
        designer.CustomUse(0.08f);
    }

    private static IEnumerable<RoleInfo> FilteredRoles()
    {
        var query = RoleInfo.allRoleInfos.Where(r => CustomOption.GetRoleOption(r.roleId) != null);

        if (filterTeam != null)
            query = query.Where(r => r.roleType == filterTeam);

        query = filterEnabled switch
        {
            EnabledFilter.Enabled => query.Where(r => AssignSelection(r) > 0),
            EnabledFilter.Disabled => query.Where(r => AssignSelection(r) <= 0),
            _ => query
        };

        return query.OrderBy(r => Array.IndexOf(TeamOrder, r.roleType))
                    .ThenBy(r => CustomOption.GetRoleOption(r.roleId)?.Id ?? int.MaxValue);
    }

    private static int AssignSelection(RoleInfo role)
        => CustomOption.GetRoleOption(role.roleId)?.GetSelection() ?? 0;

    private static string TeamLabelKey(RoleType team) => team switch
    {
        RoleType.Impostor => "help.roles.team.impostor",
        RoleType.Neutral => "help.roles.team.neutral",
        RoleType.Crewmate => "help.roles.team.crewmate",
        RoleType.Modifier => "help.roles.team.modifier",
        RoleType.Ghost => "help.roles.team.ghost",
        _ => "help.roles.team.other"
    };
}
