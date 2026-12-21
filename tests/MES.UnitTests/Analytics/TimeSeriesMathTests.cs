using MES.Analytics;

namespace MES.UnitTests.Analytics;

public class TimeSeriesMathTests
{
    [Fact]
    public void A_straight_line_is_continued_with_a_narrow_range()
    {
        var values = Enumerable.Range(1, 20).Select(day => (double)day).ToList();
        var result = TimeSeriesMath.Forecast(values, 3);
        for (var step = 1; step <= 3; step++)
        {
            result.Forecast[step - 1].ShouldBe(20 + step, 0.01);
        }
        result.ResidualStandardDeviation.ShouldBeLessThan(0.01);
        (result.UpperBound[0] - result.LowerBound[0]).ShouldBeLessThan(0.05);
    }

    [Fact]
    public void A_noisy_series_gives_a_wider_range_that_grows_with_the_horizon()
    {
        var values = new List<double> { 10, 14, 9, 15, 11, 16, 10, 14, 12, 15, 9, 16 };
        var result = TimeSeriesMath.Forecast(values, 5);
        var firstWidth = result.UpperBound[0] - result.LowerBound[0];
        var lastWidth = result.UpperBound[4] - result.LowerBound[4];
        firstWidth.ShouldBeGreaterThan(1);
        lastWidth.ShouldBeGreaterThan(firstWidth);
        for (var index = 0; index < 5; index++)
        {
            result.LowerBound[index].ShouldBeLessThanOrEqualTo(result.Forecast[index]);
            result.UpperBound[index].ShouldBeGreaterThanOrEqualTo(result.Forecast[index]);
        }
    }

    [Fact]
    public void A_constant_series_is_forecast_as_constant()
    {
        var result = TimeSeriesMath.Forecast(Enumerable.Repeat(5.0, 10).ToList(), 4);
        result.Forecast.ShouldAllBe(value => Math.Abs(value - 5) < 0.0001);
    }

    [Fact]
    public void Too_little_data_or_a_bad_horizon_is_refused()
    {
        Should.Throw<ArgumentException>(() => TimeSeriesMath.Forecast([1, 2], 3));
        Should.Throw<ArgumentException>(() => TimeSeriesMath.Forecast([1, 2, 3], 0));
        Should.Throw<ArgumentException>(() => TimeSeriesMath.DetectAnomalies([1, 2]));
        Should.Throw<ArgumentException>(() => TimeSeriesMath.DetectAnomalies([1, 2, 3], 0));
    }

    [Fact]
    public void A_big_outlier_is_found_and_ordinary_values_are_not()
    {
        var result = TimeSeriesMath.DetectAnomalies([10, 11, 10, 12, 11, 10, 95, 11, 10]);
        result.AnomalyIndexes.ShouldBe([6]);
        result.Median.ShouldBe(11);
        result.Scores[6].ShouldBeGreaterThan(3.5);
    }

    [Fact]
    public void A_low_outlier_has_a_negative_score()
    {
        var result = TimeSeriesMath.DetectAnomalies([50, 52, 51, 50, 49, 51, 2, 50, 52]);
        result.AnomalyIndexes.ShouldBe([6]);
        result.Scores[6].ShouldBeLessThan(-3.5);
    }

    [Fact]
    public void When_most_values_are_equal_the_odd_one_is_still_found()
    {
        var result = TimeSeriesMath.DetectAnomalies([5, 5, 5, 5, 6, 5, 5]);
        result.AnomalyIndexes.ShouldBe([4]);
        result.MedianAbsoluteDeviation.ShouldBe(0);
        result.Scores[0].ShouldBe(0);
    }

    [Fact]
    public void A_higher_threshold_finds_fewer_anomalies()
    {
        double[] values = [10, 11, 10, 12, 11, 10, 20, 11, 10];
        TimeSeriesMath.DetectAnomalies(values, 3.5).AnomalyIndexes.ShouldContain(6);
        TimeSeriesMath.DetectAnomalies(values, 50).AnomalyIndexes.ShouldBeEmpty();
    }

    [Fact]
    public void Median_of_even_and_odd_counts()
    {
        TimeSeriesMath.Median([3, 1, 2]).ShouldBe(2);
        TimeSeriesMath.Median([4, 1, 3, 2]).ShouldBe(2.5);
    }
}
