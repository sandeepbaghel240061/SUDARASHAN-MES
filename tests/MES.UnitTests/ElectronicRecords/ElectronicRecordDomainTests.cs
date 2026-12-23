using MES.Domain.Common;
using MES.Domain.ElectronicRecords;
using MES.ElectronicRecords;

namespace MES.UnitTests.ElectronicRecords;

public class ElectronicRecordDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly string[] SupervisorRoles = ["ProductionSupervisor"];
    private static readonly string[] QualityRoles = ["QualityManager"];

    private static EmrSignatureDefinition NewSignatureDefinition(bool enforceSequence = true)
    {
        var signatureDefinition = new EmrSignatureDefinition("SIG", null, enforceSequence);
        signatureDefinition.AddStep("SUP", "Verification", "ProductionSupervisor", 1, EmrSignatureTimeline.Delayed, false, null);
        signatureDefinition.AddStep("QA", "Approval", "QualityManager", 2, EmrSignatureTimeline.Delayed, true, null);
        return signatureDefinition;
    }

    private static EmrDefinition NewDefinition(EmrSignatureDefinition? signatureDefinition = null, bool exceptionOnlyRecord = false)
    {
        var definition = new EmrDefinition("PRESS", "Pressing", null, ["WorkOrder", "Operation"], null, 30);
        var measure = definition.AddRecord("Measure", null, "1", false, signatureDefinition?.Id);
        measure.AddField("Temperature", null, EmrFieldType.Decimal, allowNull: false, allowEdit: true);
        measure.AddField("Note", null, EmrFieldType.String, allowNull: true, allowEdit: false);
        var failure = definition.AddRecord("Failure", null, "1.1", exceptionOnlyRecord, null);
        failure.AddField("Reason", null, EmrFieldType.String, allowNull: false, allowEdit: false);
        return definition;
    }

    private static EmrHeader NewHeader(EmrDefinition definition)
    {
        var keyValues = new Dictionary<string, string> { ["WorkOrder"] = "WO-1", ["Operation"] = "10" };
        return new EmrHeader("EMR-2026-00001", definition, keyValues, null, null, null, "operator", Now);
    }

    private static Dictionary<string, string?> Temperature(string value)
    {
        return new Dictionary<string, string?> { ["Temperature"] = value };
    }

    // ---- values ---------------------------------------------------------------------------------

    [Theory]
    [InlineData(EmrFieldType.Integer, " 42 ", "42")]
    [InlineData(EmrFieldType.Decimal, "1.50", "1.5")]
    [InlineData(EmrFieldType.Boolean, "TRUE", "true")]
    [InlineData(EmrFieldType.DateTime, "2026-06-01T10:00:00+02:00", "2026-06-01T08:00:00Z")]
    [InlineData(EmrFieldType.String, "  text ", "text")]
    public void A_value_is_stored_in_one_canonical_form(EmrFieldType fieldType, string raw, string expected)
    {
        EmrValueConverter.ToCanonicalText("F", fieldType, allowNull: false, raw).ShouldBe(expected);
    }

    [Fact]
    public void A_value_of_the_wrong_type_or_an_empty_value_without_permission_is_refused()
    {
        Should.Throw<DomainException>(() => EmrValueConverter.ToCanonicalText("F", EmrFieldType.Integer, false, "1.5"));
        Should.Throw<DomainException>(() => EmrValueConverter.ToCanonicalText("F", EmrFieldType.Boolean, false, "yes"));
        Should.Throw<DomainException>(() => EmrValueConverter.ToCanonicalText("F", EmrFieldType.String, false, "  "));
        EmrValueConverter.ToCanonicalText("F", EmrFieldType.String, true, "  ").ShouldBeNull();
    }

    // ---- design ---------------------------------------------------------------------------------

    [Fact]
    public void A_definition_needs_a_key_and_unique_record_names_and_breakdown_codes()
    {
        Should.Throw<DomainException>(() => new EmrDefinition("X", "X", null, [], null, null));
        Should.Throw<DomainException>(() => new EmrDefinition("X", "X", null, ["a b"], null, null));
        var definition = NewDefinition();
        Should.Throw<DomainException>(() => definition.AddRecord("measure", null, "2", false, null));
        Should.Throw<DomainException>(() => definition.AddRecord("Other", null, "1.1", false, null));
        Should.Throw<DomainException>(() => definition.AddRecord("Other", null, "one", false, null));
    }

    [Fact]
    public void An_inline_signature_cannot_also_be_blocking_because_it_already_stops_production()
    {
        var signatureDefinition = new EmrSignatureDefinition("S", null, false);
        Should.Throw<DomainException>(
            () => signatureDefinition.AddStep("A", "Approval", "Role", 1, EmrSignatureTimeline.Inline, isBlocking: true, null));
    }

    [Fact]
    public void Breakdown_codes_sort_by_their_numbers()
    {
        var sorted = new[] { "1.10", "1.2", "2", "1" }.OrderBy(code => code, BreakdownCodeComparer.Instance).ToList();
        sorted.ShouldBe(["1", "1.2", "1.10", "2"]);
    }

    // ---- reports --------------------------------------------------------------------------------

    [Fact]
    public void The_key_of_a_report_needs_every_key_part_and_nothing_else()
    {
        var definition = NewDefinition();
        Should.Throw<DomainException>(() => new EmrHeader("N", definition, new Dictionary<string, string> { ["WorkOrder"] = "WO-1" }, null, null, null, "u", Now));
        Should.Throw<DomainException>(() => new EmrHeader(
            "N",
            definition,
            new Dictionary<string, string> { ["WorkOrder"] = "1", ["Operation"] = "2", ["Extra"] = "3" },
            null, null, null, "u", Now));
        NewHeader(definition).KeyText.ShouldBe("WorkOrder=WO-1|Operation=10");
    }

    [Fact]
    public void A_record_that_is_only_kept_for_exceptions_is_skipped_unless_it_is_an_exception()
    {
        var definition = NewDefinition(exceptionOnlyRecord: true);
        var header = NewHeader(definition);
        var failure = definition.Records.First(record => record.Name == "Failure");
        var values = new Dictionary<string, string?> { ["Reason"] = "Crack" };

        header.AddRecord(failure, null, values, isException: false, "operator", Now).ShouldBeNull();
        header.Records.Count.ShouldBe(0);
        header.AddRecord(failure, null, values, isException: true, "operator", Now).ShouldNotBeNull();
        header.Records.Count.ShouldBe(1);
    }

    [Fact]
    public void Unknown_fields_and_missing_required_values_are_refused()
    {
        var definition = NewDefinition();
        var header = NewHeader(definition);
        var measure = definition.Records.First(record => record.Name == "Measure");
        Should.Throw<DomainException>(() => header.AddRecord(measure, null, new Dictionary<string, string?> { ["Nope"] = "1" }, false, "u", Now));
        Should.Throw<DomainException>(() => header.AddRecord(measure, null, new Dictionary<string, string?>(), false, "u", Now));
    }

    [Fact]
    public void Signatures_are_given_by_the_right_role_in_sequence_and_each_one_chains_to_the_one_before()
    {
        var signatureDefinition = NewSignatureDefinition();
        var definition = NewDefinition(signatureDefinition);
        var header = NewHeader(definition);
        var measure = definition.Records.First(record => record.Name == "Measure");
        var record = header.AddRecord(measure, signatureDefinition, Temperature("180"), false, "operator", Now)!;
        var supervisorSignature = record.Signatures.First(signature => signature.StepCode == "SUP");
        var qualitySignature = record.Signatures.First(signature => signature.StepCode == "QA");
        var userId = Guid.NewGuid();

        Should.Throw<DomainException>(() => header.Sign(record.Id, qualitySignature.Id, userId, "qa", QualityRoles, false, null, Now));
        Should.Throw<DomainException>(() => header.Sign(record.Id, supervisorSignature.Id, userId, "qa", QualityRoles, false, null, Now));

        header.Sign(record.Id, supervisorSignature.Id, userId, "sup", SupervisorRoles, false, "ok", Now);
        header.Sign(record.Id, qualitySignature.Id, userId, "qa", QualityRoles, false, null, Now.AddMinutes(1));

        supervisorSignature.IsIntact.ShouldBeTrue();
        qualitySignature.PreviousSignatureHash.ShouldBe(supervisorSignature.SignatureHash);
        Should.Throw<DomainException>(() => header.Sign(record.Id, supervisorSignature.Id, userId, "sup", SupervisorRoles, false, null, Now));
    }

    [Fact]
    public void A_changed_signature_is_found_because_its_hash_no_longer_matches()
    {
        var signatureDefinition = NewSignatureDefinition();
        var definition = NewDefinition(signatureDefinition);
        var header = NewHeader(definition);
        var record = header.AddRecord(definition.Records.First(item => item.Name == "Measure"), signatureDefinition, Temperature("1"), false, "o", Now)!;
        var signature = record.Signatures.First(item => item.StepCode == "SUP");
        header.Sign(record.Id, signature.Id, Guid.NewGuid(), "sup", SupervisorRoles, false, null, Now);

        typeof(EmrSignature).GetProperty(nameof(EmrSignature.RecordDigest))!.GetSetMethod(nonPublic: true)!.Invoke(signature, ["TAMPERED"]);

        signature.IsIntact.ShouldBeFalse();
    }

    [Fact]
    public void An_open_inline_signature_blocks_the_report_and_signing_it_opens_it_again()
    {
        var signatureDefinition = new EmrSignatureDefinition("INL", null, false);
        signatureDefinition.AddStep("SUP", "Verification", "ProductionSupervisor", 1, EmrSignatureTimeline.Inline, false, null);
        var definition = NewDefinition(signatureDefinition);
        var header = NewHeader(definition);
        var measure = definition.Records.First(record => record.Name == "Measure");
        var record = header.AddRecord(measure, signatureDefinition, Temperature("1"), false, "o", Now)!;

        header.Status.ShouldBe(EmrHeaderStatus.Blocked);
        header.ProductionBlockingSignatures.Count().ShouldBe(1);
        Should.Throw<DomainException>(() => header.AddRecord(measure, signatureDefinition, Temperature("2"), false, "o", Now));

        header.Sign(record.Id, record.Signatures.Single().Id, Guid.NewGuid(), "sup", SupervisorRoles, false, null, Now);
        header.Status.ShouldBe(EmrHeaderStatus.Open);
    }

    [Fact]
    public void A_report_cannot_be_closed_while_a_blocking_signature_is_open_and_a_closed_report_is_final()
    {
        var signatureDefinition = NewSignatureDefinition();
        var definition = NewDefinition(signatureDefinition);
        var header = NewHeader(definition);
        var record = header.AddRecord(definition.Records.First(item => item.Name == "Measure"), signatureDefinition, Temperature("1"), false, "o", Now)!;

        Should.Throw<DomainException>(() => header.ChangeStatus(EmrHeaderStatus.Closed, "done", "u", Now));
        header.Sign(record.Id, record.Signatures.First(item => item.StepCode == "SUP").Id, Guid.NewGuid(), "sup", SupervisorRoles, false, null, Now);
        header.Sign(record.Id, record.Signatures.First(item => item.StepCode == "QA").Id, Guid.NewGuid(), "qa", QualityRoles, false, null, Now);

        header.ChangeStatus(EmrHeaderStatus.Closed, "done", "u", Now);
        header.ClosedAtUtc.ShouldBe(Now);
        header.RetainUntilUtc.ShouldBe(Now.AddDays(30));
        Should.Throw<DomainException>(() => header.ChangeStatus(EmrHeaderStatus.Open, "again", "u", Now));
        Should.Throw<DomainException>(() => header.CorrectFieldValue(record.Id, "Temperature", "2", "typo", "u", Now));
    }

    [Fact]
    public void The_blocked_status_cannot_be_chosen_and_a_status_needs_an_annotation()
    {
        var header = NewHeader(NewDefinition());
        Should.Throw<DomainException>(() => header.ChangeStatus(EmrHeaderStatus.Blocked, "x", "u", Now));
        Should.Throw<DomainException>(() => header.ChangeStatus(EmrHeaderStatus.Completed, " ", "u", Now));
        header.ChangeStatus(EmrHeaderStatus.Cancelled, "wrong order", "u", Now);
        header.ChangeStatus(EmrHeaderStatus.Open, "it was right", "u", Now);
        header.Status.ShouldBe(EmrHeaderStatus.Open);
        header.Annotations.Count.ShouldBe(2);
    }

    [Fact]
    public void A_correction_is_kept_with_its_reason_and_asks_for_the_signatures_again()
    {
        var signatureDefinition = NewSignatureDefinition(enforceSequence: false);
        var definition = NewDefinition(signatureDefinition);
        var header = NewHeader(definition);
        var record = header.AddRecord(definition.Records.First(item => item.Name == "Measure"), signatureDefinition, Temperature("180"), false, "o", Now)!;
        var digestBefore = record.SignedContent();
        header.Sign(record.Id, record.Signatures.First(item => item.StepCode == "SUP").Id, Guid.NewGuid(), "sup", SupervisorRoles, false, null, Now);

        Should.Throw<DomainException>(() => header.CorrectFieldValue(record.Id, "Note", "x", "r", "u", Now)); // not editable
        Should.Throw<DomainException>(() => header.CorrectFieldValue(record.Id, "Temperature", "180.0", "r", "u", Now)); // same value
        Should.Throw<DomainException>(() => header.CorrectFieldValue(record.Id, "Temperature", "170", " ", "u", Now)); // no reason
        header.CorrectFieldValue(record.Id, "Temperature", "170", "typo", "u", Now.AddMinutes(1));

        var value = record.Values.Single(item => item.FieldName == "Temperature");
        value.Value.ShouldBe("170");
        value.Changes.Single().OldValue.ShouldBe("180");
        value.Changes.Single().Reason.ShouldBe("typo");
        record.SignedContent().ShouldNotBe(digestBefore);
        record.Signatures.Count(item => item.Status == EmrSignatureStatus.Pending && item.IsRequested).ShouldBe(1);
        header.Annotations.Any(item => item.Kind == EmrAnnotationKind.FieldCorrection).ShouldBeTrue();
    }

    [Fact]
    public void An_additional_signature_can_be_requested_and_cancelled_until_it_is_signed()
    {
        var definition = NewDefinition();
        var header = NewHeader(definition);
        var record = header.AddRecord(definition.Records.First(item => item.Name == "Measure"), null, Temperature("1"), false, "o", Now)!;

        var signature = header.RequestSignature(record.Id, "Review", "QualityManager", isBlocking: true, EmrSignatureTimeline.Delayed, "please", "o", Now);
        signature.BlocksClosing.ShouldBeTrue();
        Should.Throw<DomainException>(() => header.ChangeStatus(EmrHeaderStatus.Closed, "x", "u", Now));
        header.CancelSignature(record.Id, signature.Id, "not needed", "u", Now);
        header.ChangeStatus(EmrHeaderStatus.Closed, "x", "u", Now);
        header.Status.ShouldBe(EmrHeaderStatus.Closed);
    }

    [Fact]
    public void A_cancelled_record_cannot_be_signed_and_can_be_reactivated()
    {
        var signatureDefinition = NewSignatureDefinition(enforceSequence: false);
        var definition = NewDefinition(signatureDefinition);
        var header = NewHeader(definition);
        var record = header.AddRecord(definition.Records.First(item => item.Name == "Measure"), signatureDefinition, Temperature("1"), false, "o", Now)!;
        var signatureId = record.Signatures.First(item => item.StepCode == "SUP").Id;

        header.CancelRecord(record.Id, "wrong part", "u", Now);
        Should.Throw<DomainException>(() => header.Sign(record.Id, signatureId, Guid.NewGuid(), "sup", SupervisorRoles, false, null, Now));
        header.ReactivateRecord(record.Id, "it was right", "u", Now);
        header.Sign(record.Id, signatureId, Guid.NewGuid(), "sup", SupervisorRoles, false, null, Now);
    }

    // ---- report page ----------------------------------------------------------------------------

    [Fact]
    public void The_html_preview_encodes_every_value()
    {
        var summary = new EmrReportSummaryDto(
            Guid.NewGuid(), "EMR-1", "PRESS", "Pressing", "WorkOrder=<b>1</b>", null, EmrHeaderStatus.Open, 0, 0, "u", Now, null, null);
        var field = new EmrFieldValueDto("Note", EmrFieldType.String, "<script>alert(1)</script>", false, 0);
        var record = new EmrRecordDto(Guid.NewGuid(), "Measure", "1", false, EmrRecordStatus.Active, "u", Now, [field], []);
        var report = new EmrReportDto(summary, "a & b", [record], [], Guid.NewGuid());

        var html = EmrReportRenderer.ToHtml(report);

        html.ShouldNotContain("<script>");
        html.ShouldContain("&lt;script&gt;");
        html.ShouldContain("WorkOrder=&lt;b&gt;1&lt;/b&gt;");
        html.ShouldContain("a &amp; b");
    }
}
