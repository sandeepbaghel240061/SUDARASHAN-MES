using MES.Domain.Common;
using MES.Domain.Custom;
using MES.ProcessEngine.Custom;
using MES.ProcessEngine.Custom.Projects;

namespace MES.UnitTests.Custom;

public class ProjectValidationTests
{
    private static CustomProjectBody ProjectWithTable()
    {
        var body = new CustomProjectBody();
        body.Items.Add(new ProjectItemReference { Kind = CustomKind.Table, Code = "P1-TABLE" });
        return body;
    }

    [Fact]
    public void Every_template_builds_a_valid_project_and_valid_items()
    {
        foreach (var template in ProjectTemplates.All)
        {
            var content = template.Build("T1");
            var body = content.ToProjectBody("T1", template.Code);
            Should.NotThrow(() => ProjectValidation.Validate(body), template.Code);
            foreach (var table in content.Tables) { Should.NotThrow(() => CustomValidation.ValidateTable(table.Body), template.Code); }
            foreach (var form in content.Forms) { Should.NotThrow(() => CustomValidation.ValidateForm(form.Body), template.Code); }
            foreach (var operation in content.Operations) { Should.NotThrow(() => CustomValidation.ValidateOperation(operation.Body), template.Code); }
        }
    }

    [Fact]
    public void A_link_must_stay_inside_the_portal()
    {
        var body = ProjectWithTable();
        body.Menu.Add(new ProjectMenuEntry { Key = "go", Title = "Go", Kind = ProjectMenuKind.Link, Target = "https://example.com" });
        Should.Throw<DomainException>(() => ProjectValidation.Validate(body));
        body.Menu[0].Target = "//example.com";
        Should.Throw<DomainException>(() => ProjectValidation.Validate(body));
        body.Menu[0].Target = "/production/orders";
        Should.NotThrow(() => ProjectValidation.Validate(body));
    }

    [Fact]
    public void A_menu_entry_may_only_point_at_a_part_of_the_project_and_an_existing_permission()
    {
        var body = ProjectWithTable();
        body.Menu.Add(new ProjectMenuEntry { Key = "rows", Title = "Rows", Kind = ProjectMenuKind.Table, Target = "OTHER-TABLE" });
        Should.Throw<DomainException>(() => ProjectValidation.Validate(body));
        body.Menu[0].Target = "P1-TABLE";
        Should.NotThrow(() => ProjectValidation.Validate(body));
        body.Menu[0].RequiredPermission = "no.such.permission";
        Should.Throw<DomainException>(() => ProjectValidation.Validate(body));
    }

    [Fact]
    public void A_project_cannot_contain_a_project_and_a_pareto_ranks_by_count_or_sum()
    {
        var body = new CustomProjectBody();
        body.Items.Add(new ProjectItemReference { Kind = CustomKind.Project, Code = "NESTED" });
        Should.Throw<DomainException>(() => ProjectValidation.Validate(body));

        var dashboardBody = ProjectWithTable();
        dashboardBody.Dashboards.Add(new ProjectDashboard
        {
            Code = "D1",
            Title = "D",
            Tiles = [new ProjectDashboardTile { Title = "T", Table = "P1-TABLE", Aggregate = ProjectAggregate.Average, Column = "x", GroupByColumn = "y" }],
        });
        Should.Throw<DomainException>(() => ProjectValidation.Validate(dashboardBody));
    }
}
