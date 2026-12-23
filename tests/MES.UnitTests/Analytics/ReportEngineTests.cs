using MES.Reporting;

namespace MES.UnitTests.Analytics;

public class ReportEngineTests
{
    private static readonly IReadOnlyList<ReportFieldInfo> Fields =
    [
        new("product", "Product", ReportFieldType.Text),
        new("status", "Status", ReportFieldType.Text),
        new("quantity", "Quantity", ReportFieldType.Number),
        new("scrap", "Scrap", ReportFieldType.Number),
        new("due", "Due", ReportFieldType.Date),
        new("late", "Late", ReportFieldType.Boolean),
    ];

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private static IReadOnlyDictionary<string, object?> Row(string product, string status, decimal quantity, decimal? scrap, int dueDay, bool? late)
    {
        return new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            ["product"] = product,
            ["status"] = status,
            ["quantity"] = quantity,
            ["scrap"] = scrap,
            ["due"] = new DateTimeOffset(2026, 12, dueDay, 0, 0, 0, TimeSpan.Zero),
            ["late"] = late,
        };
    }

    private static readonly IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows =
    [
        Row("BRK-1", "Completed", 100, 4, 5, false),
        Row("BRK-1", "Completed", 50, 1, 9, true),
        Row("GEAR-2", "InProgress", 20, null, 12, null),
        Row("GEAR-2", "Completed", 80, 8, 3, false),
        Row("axle-3", "Created", 10, 0, 20, null),
    ];

    private static ReportSpecification Specification(
        string[]? columns = null,
        ReportFilter[]? filters = null,
        string? sortField = null,
        bool descending = false,
        string[]? groupBy = null,
        ReportAggregate[]? aggregates = null,
        int maximumRows = ReportLimits.DefaultRows)
    {
        return new ReportSpecification(
            "test",
            columns ?? [],
            filters ?? [],
            sortField,
            descending,
            groupBy ?? [],
            aggregates ?? [],
            null,
            null,
            maximumRows);
    }

    private static ReportResult Run(ReportSpecification specification, bool sourceTruncated = false)
    {
        return ReportEngine.Execute(Fields, Rows, specification, sourceTruncated, Now);
    }

    [Fact]
    public void Without_columns_every_field_is_returned_in_dataset_order()
    {
        var result = Run(Specification());
        result.Columns.Select(column => column.Key).ShouldBe(["product", "status", "quantity", "scrap", "due", "late"]);
        result.Rows.Count.ShouldBe(5);
    }

    [Fact]
    public void Chosen_columns_keep_the_order_the_report_asks_for()
    {
        var result = Run(Specification(columns: ["quantity", "product"]));
        result.Columns.Select(column => column.Label).ShouldBe(["Quantity", "Product"]);
        result.Rows[0].ShouldBe(["100".ToDecimal(), "BRK-1"], ignoreOrder: false);
    }

    [Fact]
    public void Text_filters_ignore_case()
    {
        var equals = Run(Specification(filters: [new ReportFilter("product", ReportFilterOperator.Equals, "brk-1")]));
        equals.Rows.Count.ShouldBe(2);
        var startsWith = Run(Specification(filters: [new ReportFilter("product", ReportFilterOperator.StartsWith, "GE")]));
        startsWith.Rows.Count.ShouldBe(2);
        var contains = Run(Specification(filters: [new ReportFilter("product", ReportFilterOperator.Contains, "xle")]));
        contains.Rows.Count.ShouldBe(1);
    }

    [Fact]
    public void Number_and_date_filters_compare_by_value_not_by_text()
    {
        var big = Run(Specification(filters: [new ReportFilter("quantity", ReportFilterOperator.GreaterThanOrEqual, "80")]));
        big.Rows.Count.ShouldBe(2); // 100 and 80; as text "20" and "50" would sort after "100"
        var early = Run(Specification(filters: [new ReportFilter("due", ReportFilterOperator.LessThan, "2026-12-10")]));
        early.Rows.Count.ShouldBe(3);
    }

    [Fact]
    public void Empty_values_are_found_with_is_empty_and_do_not_match_comparisons()
    {
        Run(Specification(filters: [new ReportFilter("scrap", ReportFilterOperator.IsEmpty, null)])).Rows.Count.ShouldBe(1);
        Run(Specification(filters: [new ReportFilter("scrap", ReportFilterOperator.IsNotEmpty, null)])).Rows.Count.ShouldBe(4);
        Run(Specification(filters: [new ReportFilter("scrap", ReportFilterOperator.LessThan, "100")])).Rows.Count.ShouldBe(4);
        Run(Specification(filters: [new ReportFilter("late", ReportFilterOperator.Equals, "true")])).Rows.Count.ShouldBe(1);
    }

    [Fact]
    public void Sorting_puts_empty_values_last_in_both_directions()
    {
        var ascending = Run(Specification(columns: ["scrap"], sortField: "scrap"));
        ascending.Rows.Select(row => row[0]).ShouldBe([0m, 1m, 4m, 8m, null]);
        var descending = Run(Specification(columns: ["scrap"], sortField: "scrap", descending: true));
        descending.Rows.Select(row => row[0]).ShouldBe([8m, 4m, 1m, 0m, null]);
    }

    [Fact]
    public void Grouping_gives_one_row_per_group_with_count_and_aggregates()
    {
        var result = Run(Specification(
            groupBy: ["product"],
            aggregates:
            [
                new ReportAggregate(ReportAggregateFunction.Count, null),
                new ReportAggregate(ReportAggregateFunction.Sum, "quantity"),
                new ReportAggregate(ReportAggregateFunction.Average, "scrap"),
                new ReportAggregate(ReportAggregateFunction.Maximum, "due"),
            ]));
        result.Columns.Select(column => column.Key).ShouldBe(["product", "count", "sum_quantity", "average_scrap", "maximum_due"]);
        result.Rows.Count.ShouldBe(3);
        var brake = result.Rows.Single(row => (string?)row[0] == "BRK-1");
        brake[1].ShouldBe(2m);
        brake[2].ShouldBe(150m);
        brake[3].ShouldBe(2.5m);
        brake[4].ShouldBe(new DateTimeOffset(2026, 12, 9, 0, 0, 0, TimeSpan.Zero));
        var gear = result.Rows.Single(row => (string?)row[0] == "GEAR-2");
        gear[3].ShouldBe(8m); // the empty scrap value is not counted in the average
    }

    [Fact]
    public void Group_rows_are_sorted_by_the_first_group_field_unless_told_otherwise()
    {
        var byGroup = Run(Specification(groupBy: ["status"]));
        byGroup.Rows.Select(row => (string?)row[0]).ShouldBe(["Completed", "Created", "InProgress"]);
        var byCount = Run(Specification(groupBy: ["status"], sortField: "count", descending: true));
        byCount.Rows.Select(row => (string?)row[0]).First().ShouldBe("Completed");
    }

    [Fact]
    public void Aggregates_without_group_fields_give_a_single_total_row()
    {
        var result = Run(Specification(aggregates: [new ReportAggregate(ReportAggregateFunction.Sum, "quantity")]));
        result.Rows.Count.ShouldBe(1);
        result.Rows[0].ShouldBe([260m]);
    }

    [Fact]
    public void Rows_beyond_the_maximum_are_cut_and_the_result_says_so()
    {
        var result = Run(Specification(maximumRows: 2));
        result.Rows.Count.ShouldBe(2);
        result.MatchedRowCount.ShouldBe(5);
        result.IsTruncated.ShouldBeTrue();
        Run(Specification(), sourceTruncated: true).IsTruncated.ShouldBeTrue();
        Run(Specification()).IsTruncated.ShouldBeFalse();
    }

    [Theory]
    [InlineData("unknown", ReportFilterOperator.Equals, "x")]
    [InlineData("quantity", ReportFilterOperator.Contains, "1")]
    [InlineData("product", ReportFilterOperator.GreaterThan, "a")]
    [InlineData("quantity", ReportFilterOperator.Equals, "many")]
    [InlineData("due", ReportFilterOperator.Equals, "yesterday-ish")]
    [InlineData("late", ReportFilterOperator.Equals, "maybe")]
    [InlineData("product", ReportFilterOperator.Equals, "")]
    public void A_wrong_filter_is_refused_with_the_part_of_the_report_that_is_wrong(string field, ReportFilterOperator filterOperator, string value)
    {
        var exception = Should.Throw<ReportSpecificationException>(
            () => Run(Specification(filters: [new ReportFilter(field, filterOperator, value)])));
        exception.Field.ShouldBe("filters");
    }

    [Fact]
    public void Unknown_columns_group_fields_and_bad_aggregates_are_refused()
    {
        Should.Throw<ReportSpecificationException>(() => Run(Specification(columns: ["secret"]))).Field.ShouldBe("columns");
        Should.Throw<ReportSpecificationException>(() => Run(Specification(groupBy: ["secret"]))).Field.ShouldBe("groupBy");
        Should.Throw<ReportSpecificationException>(
            () => Run(Specification(aggregates: [new ReportAggregate(ReportAggregateFunction.Sum, "product")]))).Field.ShouldBe("aggregates");
        Should.Throw<ReportSpecificationException>(
            () => Run(Specification(aggregates: [new ReportAggregate(ReportAggregateFunction.Average, null)]))).Field.ShouldBe("aggregates");
        Should.Throw<ReportSpecificationException>(
            () => Run(Specification(groupBy: ["status"], sortField: "quantity"))).Field.ShouldBe("sortField");
        Should.Throw<ReportSpecificationException>(
            () => Run(Specification(columns: ["product"], aggregates: [new ReportAggregate(ReportAggregateFunction.Count, null)]))).Field.ShouldBe("columns");
    }

    [Fact]
    public void Integers_and_date_only_values_from_a_dataset_are_normalized()
    {
        var oddRows = new List<IReadOnlyDictionary<string, object?>>
        {
            new Dictionary<string, object?> { ["quantity"] = 7, ["due"] = new DateOnly(2026, 5, 1), ["product"] = "A" },
        };
        var fields = new List<ReportFieldInfo>
        {
            new("quantity", "Quantity", ReportFieldType.Number),
            new("due", "Due", ReportFieldType.Date),
            new("product", "Product", ReportFieldType.Text),
        };
        var result = ReportEngine.Execute(fields, oddRows, Specification(), false, Now);
        result.Rows[0][0].ShouldBe(7m);
        result.Rows[0][1].ShouldBe(new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero));
    }
}

internal static class DecimalExtensions
{
    public static decimal ToDecimal(this string text) => decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);
}
