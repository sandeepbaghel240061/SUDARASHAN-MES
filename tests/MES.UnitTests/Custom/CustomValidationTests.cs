using MES.Domain.Common;
using MES.Domain.Custom;
using MES.Domain.ProcessEngine;
using MES.ProcessEngine.Custom;

namespace MES.UnitTests.Custom;

public class CustomValidationTests
{
    private static CustomTableBody VisitTable()
    {
        return new CustomTableBody
        {
            Columns =
            [
                new CustomColumn { Name = "visitor", Type = ProcessVariableType.Text, IsRequired = true, MaximumLength = 10 },
                new CustomColumn { Name = "people", Type = ProcessVariableType.Number, DefaultValue = "1" },
            ],
        };
    }

    [Fact]
    public void A_new_row_gets_defaults_and_converted_values()
    {
        var row = CustomValidation.ConvertRow(VisitTable(), new Dictionary<string, object?> { ["visitor"] = "Dana" }, applyDefaults: true);

        row["visitor"].ShouldBe("Dana");
        row["people"].ShouldBe(1m);
    }

    [Fact]
    public void A_row_without_a_required_value_or_with_a_too_long_text_is_refused()
    {
        Should.Throw<DomainException>(() => CustomValidation.ConvertRow(VisitTable(), new Dictionary<string, object?>(), applyDefaults: true))
            .Message.ShouldContain("required");
        Should.Throw<DomainException>(() => CustomValidation.ConvertRow(
            VisitTable(),
            new Dictionary<string, object?> { ["visitor"] = "A very long visitor name" },
            applyDefaults: true)).Message.ShouldContain("longer");
        Should.Throw<DomainException>(() => CustomValidation.ConvertRow(
            VisitTable(),
            new Dictionary<string, object?> { ["visitor"] = "Dana", ["unknown"] = "x" },
            applyDefaults: true)).Message.ShouldContain("no column");
    }

    [Fact]
    public void A_table_needs_valid_distinct_column_names()
    {
        var body = new CustomTableBody { Columns = [new CustomColumn { Name = "a" }, new CustomColumn { Name = "A" }] };
        Should.Throw<DomainException>(() => CustomValidation.ValidateTable(body)).Message.ShouldContain("twice");

        body = new CustomTableBody { Columns = [new CustomColumn { Name = "1bad" }] };
        Should.Throw<DomainException>(() => CustomValidation.ValidateTable(body));
    }

    [Fact]
    public void Published_columns_cannot_be_removed_or_change_type_when_rows_exist()
    {
        var published = VisitTable();
        var withoutColumn = new CustomTableBody { Columns = [published.Columns[0]] };
        Should.Throw<DomainException>(() => CustomValidation.CheckTableChangeKeepsRows(published, withoutColumn)).Message.ShouldContain("removed");

        var changedType = VisitTable();
        changedType.Columns[1].Type = ProcessVariableType.Text;
        Should.Throw<DomainException>(() => CustomValidation.CheckTableChangeKeepsRows(published, changedType)).Message.ShouldContain("type");

        var newRequired = VisitTable();
        newRequired.Columns.Add(new CustomColumn { Name = "badge", IsRequired = true });
        Should.Throw<DomainException>(() => CustomValidation.CheckTableChangeKeepsRows(published, newRequired)).Message.ShouldContain("default");

        var addedOptional = VisitTable();
        addedOptional.Columns.Add(new CustomColumn { Name = "badge" });
        Should.NotThrow(() => CustomValidation.CheckTableChangeKeepsRows(published, addedOptional));
    }

    [Fact]
    public void A_function_runs_over_its_parameters_and_cannot_read_anything_else()
    {
        var body = new CustomFunctionBody
        {
            Parameters = [new CustomParameter { Name = "x", Type = ProcessVariableType.Number }],
            Expression = "x * 2",
            Examples = [new CustomFunctionExample { Name = "four", Arguments = { ["x"] = "4" }, Expected = "8" }],
        };
        CustomValidation.ValidateFunction(body);

        var result = CustomValidation.RunFunction(body, new Dictionary<string, object?> { ["x"] = "4" }, DateTimeOffset.UtcNow);

        result.ShouldBe(8m);
        CustomValidation.CheckExamples(body, DateTimeOffset.UtcNow).ShouldBeEmpty();

        body.Expression = "x * secretVariable";
        Should.Throw<DomainException>(() => CustomValidation.ValidateFunction(body)).Message.ShouldContain("not a parameter");
    }

    [Fact]
    public void A_failing_example_is_reported()
    {
        var body = new CustomFunctionBody
        {
            Parameters = [new CustomParameter { Name = "x", Type = ProcessVariableType.Number }],
            Expression = "x + 1",
            Examples = [new CustomFunctionExample { Name = "wrong", Arguments = { ["x"] = "1" }, Expected = "5" }],
        };

        CustomValidation.CheckExamples(body, DateTimeOffset.UtcNow).Single().ShouldContain("expected '5' but got '2'");
    }

    [Fact]
    public void An_operation_is_checked_for_outcomes_actions_and_expressions()
    {
        var valid = new CustomOperationBody
        {
            Outcomes = ["ok", "nok"],
            Settings = [new CustomSetting { Name = "limit", Kind = "Number" }],
            Actions = [new CustomAction { Type = CustomActionType.SetVariables, Assignments = "result = setting.limit + 1" }],
            OutcomeExpression = "if(result > 3, 'ok', 'nok')",
        };
        Should.NotThrow(() => CustomValidation.ValidateOperation(valid));

        var noOutcome = new CustomOperationBody { Outcomes = [] };
        Should.Throw<DomainException>(() => CustomValidation.ValidateOperation(noOutcome));

        var badAssignment = new CustomOperationBody { Actions = [new CustomAction { Assignments = "no equals sign" }] };
        Should.Throw<DomainException>(() => CustomValidation.ValidateOperation(badAssignment)).Message.ShouldContain("name = value");

        var insertWithoutTarget = new CustomOperationBody { Actions = [new CustomAction { Type = CustomActionType.TableInsert, Assignments = "a = 1" }] };
        Should.Throw<DomainException>(() => CustomValidation.ValidateOperation(insertWithoutTarget)).Message.ShouldContain("table code");

        var failWithoutMessage = new CustomOperationBody { Actions = [new CustomAction { Type = CustomActionType.Fail }] };
        Should.Throw<DomainException>(() => CustomValidation.ValidateOperation(failWithoutMessage)).Message.ShouldContain("message");
    }

    [Fact]
    public void A_form_that_saves_needs_a_target_and_choice_fields_need_choices()
    {
        var form = new CustomFormBody
        {
            Fields = [new CustomFormField { Name = "visitor" }],
            SubmitKind = CustomFormSubmitKind.Table,
        };
        Should.Throw<DomainException>(() => CustomValidation.ValidateForm(form)).Message.ShouldContain("give its code");

        form.SubmitTarget = "CT-VISITS";
        Should.NotThrow(() => CustomValidation.ValidateForm(form));

        form.Fields.Add(new CustomFormField { Name = "color", Kind = "Choice" });
        Should.Throw<DomainException>(() => CustomValidation.ValidateForm(form)).Message.ShouldContain("choice");
    }

    [Fact]
    public void The_draft_must_be_published_by_a_second_person()
    {
        var definition = new CustomDefinition(CustomKind.Table, "ct-a", "A", null, "{}", "dev.one");

        Should.Throw<DomainException>(() => definition.Publish("dev.one", DateTimeOffset.UtcNow)).Message.ShouldContain("second person");
        definition.Publish("dev.two", DateTimeOffset.UtcNow);

        definition.Status.ShouldBe(CustomStatus.Published);
        definition.HasUnpublishedChanges.ShouldBeFalse();
        definition.ChangeDraft("A", null, "{\"x\":1}", "dev.one");
        definition.HasUnpublishedChanges.ShouldBeTrue();
        definition.DiscardDraft("dev.one");
        definition.HasUnpublishedChanges.ShouldBeFalse();
    }
}
