namespace MES.IntegrationTests;

/// <summary>Browser protection headers and the closed API description.</summary>
[Collection(nameof(ApiCollection))]
public class SecurityHeadersTests(MesApiFactory factory)
{
    [Fact]
    public async Task Every_response_carries_the_browser_protection_headers()
    {
        var admin = await factory.LoginAsync();

        var response = await admin.GetAsync("/api/v1/auth/me");

        response.Headers.GetValues("X-Content-Type-Options").ShouldContain("nosniff");
        response.Headers.GetValues("X-Frame-Options").ShouldContain("DENY");
        response.Headers.GetValues("Referrer-Policy").ShouldContain("no-referrer");
        response.Headers.GetValues("Content-Security-Policy").Single().ShouldContain("frame-ancestors 'none'");
        response.Headers.GetValues("Cache-Control").Single().ShouldContain("no-store");
    }

    [Fact]
    public async Task Answers_without_a_token_are_refused_and_carry_the_headers_too()
    {
        var anonymous = factory.CreateClient();

        var response = await anonymous.GetAsync("/api/v1/inventory/stock");

        ((int)response.StatusCode).ShouldBe(401);
        response.Headers.GetValues("X-Content-Type-Options").ShouldContain("nosniff");
    }
}
