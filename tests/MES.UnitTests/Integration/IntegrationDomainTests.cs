using MES.Domain.Common;
using MES.Domain.Integration;

namespace MES.UnitTests.Integration;

public class IntegrationDomainTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static IntegrationMessage NewOutboundMessage()
    {
        return IntegrationMessage.CreateOutbound(
            Guid.NewGuid(),
            Guid.NewGuid(),
            IntegrationEntityType.ProductionOrderStatus,
            "production.order.changed",
            "PO-2026-00001",
            """{"status":"Released"}""",
            Now);
    }

    // ---- connection -----------------------------------------------------------------------------

    [Fact]
    public void A_connection_needs_a_secret_name_for_authentication_but_never_holds_the_secret()
    {
        Should.Throw<DomainException>(() => new IntegrationConnection(
            "erp", "ERP", IntegrationSystemType.Erp, null, "https://erp.example.test", IntegrationAuthMode.BearerToken, null, null, 30));
        Should.Throw<DomainException>(() => new IntegrationConnection(
            "erp", "ERP", IntegrationSystemType.Erp, null, "https://erp.example.test", IntegrationAuthMode.ApiKeyHeader, null, "ERP_KEY", 30));

        var connection = new IntegrationConnection(
            "erp", "ERP", IntegrationSystemType.Erp, null, "https://erp.example.test/", IntegrationAuthMode.ApiKeyHeader, "X-Api-Key", "ERP_KEY", 30);

        connection.Code.ShouldBe("ERP");
        connection.BaseUrl.ShouldBe("https://erp.example.test");
        connection.SecretName.ShouldBe("ERP_KEY");
    }

    [Theory]
    [InlineData("ftp://erp.example.test")]
    [InlineData("erp.example.test")]
    [InlineData("https://user:password@erp.example.test")]
    public void Base_addresses_must_be_plain_http_or_https_without_credentials(string baseUrl)
    {
        Should.Throw<DomainException>(() => new IntegrationConnection(
            "ERP", "ERP", IntegrationSystemType.Erp, null, baseUrl, IntegrationAuthMode.None, null, null, 30));
    }

    [Fact]
    public void Connection_test_results_are_recorded()
    {
        var connection = new IntegrationConnection(
            "ERP", "ERP", IntegrationSystemType.Erp, null, null, IntegrationAuthMode.None, null, null, 30);

        connection.RecordTest(true, "Reachable (HTTP 200).", Now);

        connection.LastTestSucceeded.ShouldBe(true);
        connection.LastTestedAtUtc.ShouldBe(Now);
    }

    // ---- flow -----------------------------------------------------------------------------------

    [Fact]
    public void Flows_only_allow_the_matching_direction_for_the_kind_of_data()
    {
        Should.Throw<DomainException>(() => new IntegrationFlow(
            Guid.NewGuid(), "Orders out", IntegrationDirection.Outbound, IntegrationEntityType.Material, "/m", "POST"));
        Should.Throw<DomainException>(() => new IntegrationFlow(
            Guid.NewGuid(), "Status in", IntegrationDirection.Inbound, IntegrationEntityType.ProductionOrderStatus, null, "POST"));
        Should.Throw<DomainException>(() => new IntegrationFlow(
            Guid.NewGuid(), "Out", IntegrationDirection.Outbound, IntegrationEntityType.ProductionConfirmation, "https://evil.test/x", "POST"));
        Should.Throw<DomainException>(() => new IntegrationFlow(
            Guid.NewGuid(), "Out", IntegrationDirection.Outbound, IntegrationEntityType.ProductionConfirmation, "/x", "DELETE"));

        var flow = new IntegrationFlow(
            Guid.NewGuid(), "Status", IntegrationDirection.Outbound, IntegrationEntityType.ProductionOrderStatus, "/orders/status", "put");
        flow.HttpMethod.ShouldBe("PUT");
    }

    [Fact]
    public void Flow_fields_are_numbered_and_target_names_must_be_unique()
    {
        var flow = new IntegrationFlow(
            Guid.NewGuid(), "Materials", IntegrationDirection.Inbound, IntegrationEntityType.Material, null, "POST");

        flow.ReplaceFields(
        [
            new FieldDefinition("matnr", "code", FieldTransform.UpperCase, true, null, null),
            new FieldDefinition("maktx", "name", FieldTransform.None, true, null, null),
        ]);

        flow.Fields.Select(field => field.Sequence).ShouldBe([1, 2]);
        Should.Throw<DomainException>(() => flow.ReplaceFields(
        [
            new FieldDefinition("a", "code", FieldTransform.None, false, null, null),
            new FieldDefinition("b", "CODE", FieldTransform.None, false, null, null),
        ]));
        Should.Throw<DomainException>(() => flow.ReplaceFields(
            [new FieldDefinition("unit", "baseUom", FieldTransform.Lookup, false, null, null)]));
    }

    // ---- messages and retries -------------------------------------------------------------------

    [Fact]
    public void Retry_delays_grow_and_stop_growing_at_the_last_step()
    {
        IntegrationRetryPolicy.DelayAfterAttempt(1).ShouldBe(TimeSpan.FromMinutes(1));
        IntegrationRetryPolicy.DelayAfterAttempt(2).ShouldBe(TimeSpan.FromMinutes(5));
        IntegrationRetryPolicy.DelayAfterAttempt(5).ShouldBe(TimeSpan.FromHours(6));
        IntegrationRetryPolicy.DelayAfterAttempt(50).ShouldBe(TimeSpan.FromHours(6));
    }

    [Theory]
    [InlineData(400, true)]
    [InlineData(404, true)]
    [InlineData(422, true)]
    [InlineData(408, false)]
    [InlineData(423, false)]
    [InlineData(429, false)]
    [InlineData(500, false)]
    [InlineData(503, false)]
    public void Only_client_errors_that_will_not_improve_are_permanent(int statusCode, bool expectedPermanent)
    {
        IntegrationRetryPolicy.IsPermanentHttpFailure(statusCode).ShouldBe(expectedPermanent);
    }

    [Fact]
    public void A_failed_delivery_is_planned_again_and_becomes_a_dead_letter_after_the_last_attempt()
    {
        var message = NewOutboundMessage();
        message.Status.ShouldBe(IntegrationMessageStatus.Pending);
        message.IdempotencyKey.ShouldBe(message.Id.ToString());

        message.BeginAttempt(Now);
        message.Fail("HTTP 503", 503, false, 3, Now);
        message.Status.ShouldBe(IntegrationMessageStatus.Failed);
        message.NextAttemptAtUtc.ShouldBe(Now.AddMinutes(1));

        message.BeginAttempt(Now);
        message.Fail("HTTP 503", 503, false, 3, Now);
        message.NextAttemptAtUtc.ShouldBe(Now.AddMinutes(5));

        message.BeginAttempt(Now);
        message.Fail("HTTP 503", 503, false, 3, Now);
        message.Status.ShouldBe(IntegrationMessageStatus.DeadLetter);
        message.NextAttemptAtUtc.ShouldBeNull();
        message.CompletedAtUtc.ShouldBe(Now);
        message.IsFinished.ShouldBeTrue();
    }

    [Fact]
    public void A_permanent_failure_is_a_dead_letter_at_once_and_can_be_requeued()
    {
        var message = NewOutboundMessage();
        message.BeginAttempt(Now);
        message.Fail("HTTP 400", 400, true, 6, Now);

        message.Status.ShouldBe(IntegrationMessageStatus.DeadLetter);

        message.Requeue(Now.AddHours(1));
        message.Status.ShouldBe(IntegrationMessageStatus.Pending);
        message.AttemptCount.ShouldBe(0);
        message.NextAttemptAtUtc.ShouldBe(Now.AddHours(1));
        message.ErrorMessage.ShouldBeNull();
    }

    [Fact]
    public void Successful_and_discarded_messages_cannot_be_retried_or_changed()
    {
        var message = NewOutboundMessage();
        message.BeginAttempt(Now);
        message.Succeed(200, null, Now);

        Should.Throw<DomainException>(() => message.Requeue(Now));
        Should.Throw<DomainException>(() => message.Discard("no", Now));
        Should.Throw<DomainException>(() => message.BeginAttempt(Now));

        var other = NewOutboundMessage();
        other.Discard("Order was cancelled in the ERP", Now);
        other.Status.ShouldBe(IntegrationMessageStatus.Discarded);
        other.ErrorMessage!.ShouldContain("cancelled");
    }

    [Fact]
    public void A_failed_inbound_message_waits_for_a_person_and_has_no_automatic_retry()
    {
        var message = IntegrationMessage.CreateInbound(
            Guid.NewGuid(), null, IntegrationEntityType.Material, "MAT-1", "sender-id-1", """{"code":"MAT-1"}""", Now);
        message.Direction.ShouldBe(IntegrationDirection.Inbound);

        message.BeginAttempt(Now);
        message.FailInbound("Unit of measure 'XYZ' does not exist in the MES.", Now);

        message.Status.ShouldBe(IntegrationMessageStatus.Failed);
        message.NextAttemptAtUtc.ShouldBeNull();
        message.IsFinished.ShouldBeFalse();
        message.Requeue(Now);
        message.Status.ShouldBe(IntegrationMessageStatus.Pending);
    }
}
