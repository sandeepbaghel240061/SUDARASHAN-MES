using MES.Application.Abstractions;
using MES.Domain.Production;
using MES.Infrastructure.Persistence;
using MES.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MES.IntegrationTests;

/// <summary>
/// Records that carry no plant of their own (order components, operations, events, kits, lots...) follow their
/// order, so they show and save only for the picked part of the organization.
/// </summary>
[Collection(nameof(ApiCollection))]
public class OrganizationFilterOnRecordsTests(MesApiFactory factory)
{
    private const string Prod = "/api/v1/production";
    private const string Org = "/api/v1/organization";
    private const string Access = "/api/v1/organization-access";

    [Fact]
    public async Task Order_children_follow_the_plant_of_the_order_in_queries_and_saves()
    {
        var admin = await factory.LoginAsync();
        await TestUsers.CreateAsync(admin, "rec.qa", "QualityManager");
        await TestUsers.CreateAsync(admin, "rec.planner", "ProductionPlanner");
        var qa = await factory.LoginAsync("rec.qa", TestUsers.Password);
        var planner = await factory.LoginAsync("rec.planner", TestUsers.Password);

        var (product, _, plantWithOrder, _) = await ProductionApiTests.SetUpProductAsync(admin, qa, "OF");
        var order = await (await planner.PostJsonAsync($"{Prod}/orders", new { productId = product, plantId = plantWithOrder, quantity = 5, release = true })).JsonAsync();
        var orderId = order.GetProperty("id").GetGuid();

        // A second company with its own plant and a user who may only see that plant.
        var company = await CreateAsync(admin, "companies", new { level = "Company", code = "REC-CO", name = "Records company", legalName = "Records company", countryCode = "IN", currencyCode = "INR", timeZoneId = "UTC" });
        var otherPlant = await CreateAsync(admin, "plants", new { level = "Plant", parentId = company, code = "REC-P", name = "Other plant", timeZoneId = "UTC", countryCode = "IN" });
        var userId = await TestUsers.CreateAsync(admin, "rec.other", "PlantManager");
        (await admin.PutJsonAsync($"{Access}/users/{userId}", new { units = new[] { new { level = "Plant", unitId = otherPlant } } })).IsSuccessStatusCode.ShouldBeTrue();

        using var scope = factory.Services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<MesDbContext>>();
        var tenantId = scope.ServiceProvider.GetRequiredService<MesDbContext>().Tenants.IgnoreQueryFilters().Select(tenant => tenant.Id).First();

        // The administrator-like view (no grants) sees the order's components, operations and events.
        using (var everyone = new MesDbContext(options, new FixedTenant(tenantId), new FixedUser(tenantId, Guid.NewGuid())))
        {
            (await everyone.Set<OrderComponent>().CountAsync(component => component.ProductionOrderId == orderId)).ShouldBeGreaterThan(0);
        }

        // The user of the other plant sees none of them, although these rows have no plant column.
        using var restricted = new MesDbContext(options, new FixedTenant(tenantId), new FixedUser(tenantId, userId));
        (await restricted.Set<ProductionOrder>().CountAsync(productionOrder => productionOrder.Id == orderId)).ShouldBe(0);
        (await restricted.Set<OrderComponent>().CountAsync(component => component.ProductionOrderId == orderId)).ShouldBe(0);
        (await restricted.Set<OrderEvent>().CountAsync(orderEvent => orderEvent.ProductionOrderId == orderId)).ShouldBe(0);

        // Saving a child of an order outside the user's part is refused.
        var newEvent = (OrderEvent)Activator.CreateInstance(
            typeof(OrderEvent),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
            null,
            [orderId, OrderEventKind.Changed, DateTimeOffset.UtcNow, "test", "Not allowed", null],
            null)!;
        restricted.Set<OrderEvent>().Add(newEvent);
        await Should.ThrowAsync<MES.Application.Common.ForbiddenException>(() => restricted.SaveChangesAsync());
    }

    private static async Task<Guid> CreateAsync(HttpClient client, string route, object body)
    {
        var response = await client.PostJsonAsync($"{Org}/{route}", body);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(await response.Content.ReadAsStringAsync());
        }
        return (await response.JsonAsync()).GetProperty("id").GetGuid();
    }

    private sealed class FixedTenant(Guid tenantId) : ITenantContext
    {
        public Guid? TenantId => tenantId;
        public IDisposable Use(Guid tenant) => new NoOp();
        private sealed class NoOp : IDisposable { public void Dispose() { } }
    }

    private sealed class FixedUser(Guid tenantId, Guid userId) : ICurrentUser
    {
        public bool IsAuthenticated => true;
        public Guid? UserId => userId;
        public string? UserName => "test";
        public Guid? TenantId => tenantId;
        public Guid? SessionId => null;
    }
}
