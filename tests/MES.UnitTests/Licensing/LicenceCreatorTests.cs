using MES.LicenceCreator.Services;
using MES.Licensing;
using Shouldly;

namespace MES.UnitTests.Licensing;

public class LicenceCreatorTests
{
    private const string Passphrase = "a long test passphrase";

    private static (LicenceIssuer Issuer, AuthorityKeyService Authority, CreatorStorage Storage) Create()
    {
        var storage = new CreatorStorage(TempDirectory.Create());
        var authority = new AuthorityKeyService(storage);
        var customers = new CustomerRegistry(storage);
        customers.Save(new LicenceCustomer { CustomerId = "acme", Name = "Acme Works" });
        return (new LicenceIssuer(storage, authority, customers, new FixedTimeProvider(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero))), authority, storage);
    }

    private static LicenceIssueRequest Request() => new()
    {
        CustomerId = "ACME",
        ValidFrom = new DateOnly(2026, 6, 1),
        ValidUntil = new DateOnly(2027, 5, 31),
        Features = [LicenceFeatures.Production, LicenceFeatures.Quality],
        MaxActiveUsers = 20,
    };

    [Fact]
    public void The_key_pair_is_created_once_with_a_strong_passphrase_and_never_replaced()
    {
        var (_, authority, storage) = Create();

        authority.Generate("short").Succeeded.ShouldBeFalse();
        authority.Generate(Passphrase).Succeeded.ShouldBeTrue();
        authority.Generate(Passphrase).Succeeded.ShouldBeFalse();
        File.ReadAllText(storage.PrivateKeyPath).ShouldContain("ENCRYPTED PRIVATE KEY");
        File.ReadAllText(storage.PublicKeyPath).ShouldContain("PUBLIC KEY");
        File.ReadAllText(storage.PublicKeyPath).ShouldNotContain("PRIVATE");
    }

    [Fact]
    public void An_issued_licence_verifies_with_the_public_key_and_works_in_the_evaluator()
    {
        var (issuer, authority, _) = Create();
        authority.Generate(Passphrase);

        var result = issuer.Issue(Request(), Passphrase);

        result.Succeeded.ShouldBeTrue(result.Message);
        var verification = LicenceVerifier.Verify(result.FileText, authority.PublicKeyPem);
        verification.IsValid.ShouldBeTrue();
        verification.Payload!.Customer.Name.ShouldBe("Acme Works");
        verification.Payload.Features.ShouldBe(["Production", "Quality"]);
        verification.Payload.Limits.MaxActiveUsers.ShouldBe(20);
        issuer.Register().Count.ShouldBe(1);
        issuer.ReadFile(result.Record!.LicenceId).ShouldBe(result.FileText);
    }

    [Fact]
    public void The_private_key_is_not_in_the_licence_file()
    {
        var (issuer, authority, storage) = Create();
        authority.Generate(Passphrase);

        var result = issuer.Issue(Request(), Passphrase);

        result.FileText.ShouldNotContain("PRIVATE");
        result.FileText.ShouldNotContain(File.ReadAllText(storage.PrivateKeyPath).Trim());
    }

    [Fact]
    public void A_wrong_passphrase_or_bad_input_issues_nothing()
    {
        var (issuer, authority, _) = Create();
        authority.Generate(Passphrase);

        issuer.Issue(Request(), "the wrong passphrase").Succeeded.ShouldBeFalse();
        var noModules = Request();
        noModules.Features = [];
        issuer.Issue(noModules, Passphrase).Succeeded.ShouldBeFalse();
        var backwards = Request();
        backwards.ValidUntil = new DateOnly(2026, 1, 1);
        issuer.Issue(backwards, Passphrase).Succeeded.ShouldBeFalse();
        var unknownCustomer = Request();
        unknownCustomer.CustomerId = "NOBODY";
        issuer.Issue(unknownCustomer, Passphrase).Succeeded.ShouldBeFalse();
        var unknownModule = Request();
        unknownModule.Features = ["Teleportation"];
        issuer.Issue(unknownModule, Passphrase).Succeeded.ShouldBeFalse();

        issuer.Register().ShouldBeEmpty();
    }

    [Fact]
    public void A_licence_without_end_date_and_with_installation_binding_is_supported()
    {
        var (issuer, authority, _) = Create();
        authority.Generate(Passphrase);
        var request = Request();
        request.ValidUntil = null;
        request.InstallationId = " MES-ABC ";

        var result = issuer.Issue(request, Passphrase);

        var payload = LicenceVerifier.Verify(result.FileText, authority.PublicKeyPem).Payload!;
        payload.ValidUntilUtc.ShouldBeNull();
        payload.InstallationId.ShouldBe("MES-ABC");
    }
}
