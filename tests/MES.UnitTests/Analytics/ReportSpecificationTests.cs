using MES.Reporting;

namespace MES.UnitTests.Analytics;

public class ReportSpecificationTests
{
    [Fact]
    public void Lists_left_out_of_a_request_become_empty_lists()
    {
        // This is what System.Text.Json produces for {"datasetKey":"production-orders"}.
        var specification = new ReportSpecification("production-orders", null!, null!, null, false, null!, null!, null, null);

        var normalized = specification.WithEmptyListsInsteadOfNull();

        normalized.Columns.ShouldBeEmpty();
        normalized.Filters.ShouldBeEmpty();
        normalized.GroupBy.ShouldBeEmpty();
        normalized.Aggregates.ShouldBeEmpty();
        normalized.DatasetKey.ShouldBe("production-orders");
    }

    [Fact]
    public void Lists_that_are_present_are_kept()
    {
        var specification = new ReportSpecification(
            "production-orders",
            ["number", "status"],
            [],
            "number",
            true,
            [],
            [],
            null,
            null);

        var normalized = specification.WithEmptyListsInsteadOfNull();

        normalized.Columns.ShouldBe(["number", "status"]);
        normalized.SortField.ShouldBe("number");
        normalized.SortDescending.ShouldBeTrue();
    }
}
