using MES.PerformanceTests;

namespace MES.UnitTests;

/// <summary>The load test runner is a test tool, but its numbers decide pass or fail, so they are tested too.</summary>
public class LoadTestToolTests
{
    [Fact]
    public void Percentile_uses_the_nearest_rank_method()
    {
        var statistics = new LatencyStatistics();
        for (var duration = 1; duration <= 100; duration++)
        {
            statistics.Record(duration, succeeded: true);
        }

        statistics.Percentile(50).ShouldBe(50);
        statistics.Percentile(95).ShouldBe(95);
        statistics.Percentile(99).ShouldBe(99);
        statistics.Percentile(100).ShouldBe(100);
        statistics.Maximum.ShouldBe(100);
        statistics.Average.ShouldBe(50.5);
    }

    [Fact]
    public void Empty_statistics_report_zero_instead_of_failing()
    {
        var statistics = new LatencyStatistics();

        statistics.Percentile(95).ShouldBe(0);
        statistics.Average.ShouldBe(0);
        statistics.ErrorPercent.ShouldBe(0);
    }

    [Fact]
    public void Percentile_outside_zero_to_one_hundred_is_refused()
    {
        var statistics = new LatencyStatistics();

        Should.Throw<ArgumentOutOfRangeException>(() => statistics.Percentile(101));
        Should.Throw<ArgumentOutOfRangeException>(() => statistics.Percentile(-1));
    }

    [Fact]
    public void Failures_are_counted_and_turned_into_a_percentage()
    {
        var statistics = new LatencyStatistics();
        statistics.Record(10, succeeded: true);
        statistics.Record(10, succeeded: true);
        statistics.Record(10, succeeded: true);
        statistics.Record(10, succeeded: false);

        statistics.RequestCount.ShouldBe(4);
        statistics.FailureCount.ShouldBe(1);
        statistics.ErrorPercent.ShouldBe(25);
    }

    [Fact]
    public async Task Statistics_can_be_recorded_from_many_threads_at_once()
    {
        var statistics = new LatencyStatistics();

        var workers = Enumerable.Range(0, 8)
            .Select(_ => Task.Run(() =>
            {
                for (var index = 0; index < 1000; index++)
                {
                    statistics.Record(index, succeeded: index % 10 != 0);
                }
            }));
        await Task.WhenAll(workers);

        statistics.RequestCount.ShouldBe(8000);
        statistics.FailureCount.ShouldBe(800);
    }

    [Fact]
    public void Options_are_read_from_the_command_line()
    {
        var options = LoadTestOptions.Parse(
        [
            "--base-url", "https://mes.example.com",
            "--concurrency", "25",
            "--duration", "60",
            "--scenarios", "health, report",
            "--max-p95-ms", "250.5",
            "--max-error-percent", "0"
        ]);

        options.BaseUrl.ShouldBe("https://mes.example.com");
        options.Concurrency.ShouldBe(25);
        options.DurationSeconds.ShouldBe(60);
        options.ScenarioNames.ShouldBe(["health", "report"]);
        options.MaximumP95Milliseconds.ShouldBe(250.5);
        options.MaximumErrorPercent.ShouldBe(0);
    }

    [Theory]
    [InlineData("--concurrency", "0")]
    [InlineData("--concurrency", "many")]
    [InlineData("--duration", "-5")]
    [InlineData("--max-p95-ms", "fast")]
    public void Wrong_option_values_are_refused(string name, string value)
    {
        Should.Throw<ArgumentException>(() => LoadTestOptions.Parse([name, value]));
    }

    [Fact]
    public void An_option_without_a_value_and_a_stray_word_are_refused()
    {
        Should.Throw<ArgumentException>(() => LoadTestOptions.Parse(["--duration"]));
        Should.Throw<ArgumentException>(() => LoadTestOptions.Parse(["stray"]));
    }

    [Fact]
    public void A_result_that_is_too_slow_or_has_too_many_failures_breaks_the_limits()
    {
        var options = new LoadTestOptions { MaximumP95Milliseconds = 200, MaximumErrorPercent = 1 };
        var good = new ScenarioResult("a", "a", 5, 10, 1000, 5, 100, 20, 15, 150, 180, 300);
        var slow = good with { P95Milliseconds = 450 };
        var failing = good with { Failures = 50 };
        var empty = good with { Requests = 0, Failures = 0 };

        good.CheckLimits(options).ShouldBeEmpty();
        slow.CheckLimits(options).Count.ShouldBe(1);
        failing.CheckLimits(options).Count.ShouldBe(1);
        empty.CheckLimits(options).ShouldNotBeEmpty();
    }

    [Fact]
    public void A_p95_limit_of_zero_switches_the_speed_check_off()
    {
        var options = new LoadTestOptions { MaximumP95Milliseconds = 0 };
        var slow = new ScenarioResult("a", "a", 5, 10, 1000, 0, 100, 900, 800, 2000, 3000, 5000);

        slow.CheckLimits(options).ShouldBeEmpty();
    }
}
