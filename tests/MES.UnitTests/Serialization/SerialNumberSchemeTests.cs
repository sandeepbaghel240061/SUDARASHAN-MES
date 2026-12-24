using MES.Domain.Common;
using MES.Domain.Serialization;

namespace MES.UnitTests.Serialization;

public class SerialNumberSchemeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 9, 0, 0, TimeSpan.Zero);
    private static readonly SerialNumberContext Context = new(Now, "PO-2026-00007", "L1", "PUN1", "PUMP");

    [Fact]
    public void The_pattern_tokens_are_filled_and_the_sequence_is_padded()
    {
        var scheme = new SerialNumberScheme(Guid.NewGuid(), "sn{yy}{mm}-{line}-{seq}", 6, 1, SerialResetPolicy.Never);
        scheme.Format(42, Context).ShouldBe("SN2612-L1-000042");
        new SerialNumberScheme(Guid.NewGuid(), "{ORDER}/{PLANT}/{YYYY}{DD}-{SEQ}", 3, 1, SerialResetPolicy.Never)
            .Format(5, Context).ShouldBe("PO-2026-00007/PUN1/202624-005");
    }

    [Theory]
    [InlineData("NO-NUMBER")]
    [InlineData("{SEQ}{SEQ}")]
    [InlineData("A{BAD}-{SEQ}")]
    [InlineData("A {SEQ}")]
    [InlineData("{SEQ")]
    [InlineData("")]
    public void A_wrong_pattern_is_refused(string pattern)
    {
        Should.Throw<DomainException>(() => SerialNumberScheme.ValidatePattern(pattern));
    }

    [Fact]
    public void A_pattern_that_can_exceed_the_column_is_refused()
    {
        Should.Throw<DomainException>(() => new SerialNumberScheme(Guid.NewGuid(), "{ORDER}-{ORDER}-{SEQ}", 12, 1, SerialResetPolicy.Never));
    }

    [Fact]
    public void Reserving_counts_up_and_restarts_in_a_new_period()
    {
        var scheme = new SerialNumberScheme(Guid.NewGuid(), "SN-{SEQ}", 4, 100, SerialResetPolicy.Monthly);
        scheme.Reserve(3, Now).ShouldBe(100);
        scheme.Reserve(2, Now.AddDays(3)).ShouldBe(103);
        scheme.NextSequence.ShouldBe(105);
        scheme.Reserve(1, Now.AddMonths(1)).ShouldBe(100);
        Should.Throw<DomainException>(() => scheme.Reserve(0, Now));
    }

    [Fact]
    public void A_never_resetting_scheme_keeps_counting_across_years()
    {
        var scheme = new SerialNumberScheme(Guid.NewGuid(), "SN-{SEQ}", 4, 1, SerialResetPolicy.Never);
        scheme.Reserve(10, Now);
        scheme.Reserve(1, Now.AddYears(2)).ShouldBe(11);
    }

    [Fact]
    public void A_granularity_rule_needs_a_scope_and_a_level()
    {
        Should.Throw<DomainException>(() => new DefectGranularityRule(DefectGranularityScope.Plant, Guid.Empty, DefectGranularity.Unit));
        Should.Throw<DomainException>(() => new DefectGranularityRule(DefectGranularityScope.Plant, Guid.NewGuid(), DefectGranularity.Unspecified));
        new DefectGranularityRule(DefectGranularityScope.Product, Guid.NewGuid(), DefectGranularity.Order).Granularity.ShouldBe(DefectGranularity.Order);
    }
}
