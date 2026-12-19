using MES.Domain.Common;
using MES.Domain.Workforce;
using MES.Workforce;

namespace MES.UnitTests.Workforce;

public class QualificationTests
{
    private static readonly DateOnly Today = new(2026, 6, 1);
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static QualificationData Data(
        QualificationLevel level = QualificationLevel.Qualified,
        DateOnly? validUntil = null,
        string? certificateNumber = null,
        Guid? workCenterId = null)
    {
        return new QualificationData(level, Today, validUntil, certificateNumber, null, workCenterId, null);
    }

    [Fact]
    public void Validity_defaults_from_the_skill_and_expiry_ends_the_permission()
    {
        var skill = new Skill("WELD-TIG", "TIG welding", "Welding", null, false, 12);
        var qualification = new OperatorQualification(Guid.NewGuid(), skill, Data(), Now, "trainer");

        qualification.ValidUntil.ShouldBe(Today.AddMonths(12));
        qualification.AllowsWork(Today.AddMonths(12), null).ShouldBeTrue();
        qualification.AllowsWork(Today.AddMonths(12).AddDays(1), null).ShouldBeFalse();
        qualification.IsExpired(Today.AddMonths(12).AddDays(1)).ShouldBeTrue();
    }

    [Fact]
    public void Trainees_and_revoked_qualifications_do_not_allow_work()
    {
        var skill = new Skill("PRESS", "Press operation", null, null, false, null);
        var trainee = new OperatorQualification(Guid.NewGuid(), skill, Data(QualificationLevel.Trainee), Now, "trainer");
        trainee.AllowsWork(Today, null).ShouldBeFalse();

        var qualified = new OperatorQualification(Guid.NewGuid(), skill, Data(), Now, "trainer");
        qualified.AllowsWork(Today, null).ShouldBeTrue();
        qualified.Revoke("Safety incident", Now, "supervisor");
        qualified.AllowsWork(Today, null).ShouldBeFalse();
        Should.Throw<DomainException>(() => qualified.Revoke("again", Now, "supervisor"));

        qualified.Renew(skill, Data(QualificationLevel.Expert), Now, "trainer");
        qualified.Status.ShouldBe(QualificationStatus.Active);
        qualified.RevokeReason.ShouldBeNull();
        qualified.AllowsWork(Today, null).ShouldBeTrue();
    }

    [Fact]
    public void Work_center_scoped_qualification_only_applies_there()
    {
        var workCenterId = Guid.NewGuid();
        var skill = new Skill("CNC", "CNC machining", null, null, false, null);
        var qualification = new OperatorQualification(Guid.NewGuid(), skill, Data(workCenterId: workCenterId), Now, "trainer");

        qualification.AllowsWork(Today, workCenterId).ShouldBeTrue();
        qualification.AllowsWork(Today, Guid.NewGuid()).ShouldBeFalse();
        qualification.AllowsWork(Today, null).ShouldBeFalse();
    }

    [Fact]
    public void Certificate_skills_need_a_certificate_and_inactive_skills_cannot_be_granted()
    {
        var skill = new Skill("ESD", "ESD handling", null, null, true, 24);
        Should.Throw<DomainException>(() => new OperatorQualification(Guid.NewGuid(), skill, Data(), Now, "trainer"));
        new OperatorQualification(Guid.NewGuid(), skill, Data(certificateNumber: "ESD-123"), Now, "trainer").CertificateNumber.ShouldBe("ESD-123");

        skill.SetActive(false);
        Should.Throw<DomainException>(() => new OperatorQualification(Guid.NewGuid(), skill, Data(certificateNumber: "ESD-124"), Now, "trainer"));
    }

    [Fact]
    public void A_qualification_cannot_expire_before_it_was_granted()
    {
        var skill = new Skill("PAINT", "Painting", null, null, false, null);
        Should.Throw<DomainException>(() => new OperatorQualification(Guid.NewGuid(), skill, Data(validUntil: Today.AddDays(-1)), Now, "trainer"));
    }

    [Fact]
    public void Missing_qualification_is_described_for_the_operator()
    {
        var skill = new Skill("SOLDER", "Soldering", null, null, false, null);
        var workCenterId = Guid.NewGuid();
        QualificationChecker.DescribeMissingQualification([], Today, null).ShouldBe("no qualification");

        var trainee = new OperatorQualification(Guid.NewGuid(), skill, Data(QualificationLevel.Trainee), Now, "trainer");
        QualificationChecker.DescribeMissingQualification([trainee], Today, null).ShouldBe("still a trainee");

        var expired = new OperatorQualification(Guid.NewGuid(), skill, Data(validUntil: Today.AddDays(10)), Now, "trainer");
        QualificationChecker.DescribeMissingQualification([expired], Today.AddDays(11), null).ShouldStartWith("qualification expired on");

        var elsewhere = new OperatorQualification(Guid.NewGuid(), skill, Data(workCenterId: Guid.NewGuid()), Now, "trainer");
        QualificationChecker.DescribeMissingQualification([elsewhere], Today, workCenterId).ShouldBe("qualified only at another work center");

        var revoked = new OperatorQualification(Guid.NewGuid(), skill, Data(), Now, "trainer");
        revoked.Revoke("Left the team", Now, "supervisor");
        QualificationChecker.DescribeMissingQualification([revoked], Today, null).ShouldBe("qualification revoked");
    }
}
