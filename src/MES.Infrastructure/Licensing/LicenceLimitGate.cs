using MES.Application.Licensing;
using MES.Infrastructure.Persistence;
using MES.Licensing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MES.Infrastructure.Licensing;

/// <summary>Counts what exists and refuses to add more than the licence allows. Never removes anything.</summary>
internal sealed class LicenceLimitGate(MesDbContext dbContext, ILicenceProvider licenceProvider) : ILicenceLimitGate
{
    public async Task<int> CountUsedAsync(LicensedLimit limit, CancellationToken cancellationToken = default)
    {
        return limit switch
        {
            LicensedLimit.ActiveUsers => await dbContext.Users.CountAsync(user => user.IsActive, cancellationToken),
            LicensedLimit.Plants => await dbContext.Plants.CountAsync(plant => plant.IsActive, cancellationToken),
            _ => await dbContext.Machines.CountAsync(machine => machine.IsActive, cancellationToken),
        };
    }

    public async Task EnsureCanAddAsync(LicensedLimit limit, CancellationToken cancellationToken = default)
    {
        var status = licenceProvider.Current;
        var maximum = limit switch
        {
            LicensedLimit.ActiveUsers => status.Limits.MaxActiveUsers,
            LicensedLimit.Plants => status.Limits.MaxPlants,
            LicensedLimit.Machines => status.Limits.MaxMachines,
            _ => null,
        };
        if (maximum is null)
        {
            return;
        }

        var currentCount = await CountUsedAsync(limit, cancellationToken);
        if (currentCount < maximum.Value)
        {
            return;
        }

        var (code, noun) = limit switch
        {
            LicensedLimit.ActiveUsers => ("licence.limit_users", "active users"),
            LicensedLimit.Plants => ("licence.limit_plants", "plants"),
            _ => ("licence.limit_machines", "machines"),
        };
        throw new LicenceLimitException(
            code,
            $"The licence allows {maximum.Value} {noun} and {currentCount} already exist. Nothing was changed. " +
            "Deactivate one that is no longer needed, or ask your supplier for a licence with a higher limit and load it in the Configuration Manager.");
    }
}

public static class LicenceLimitGateRegistration
{
    /// <summary>Uses the licence (see AddMesLicensing) to limit users, plants and machines. Call after AddMesInfrastructure.</summary>
    public static IServiceCollection AddMesLicenceLimitGate(this IServiceCollection services)
    {
        services.AddScoped<ILicenceLimitGate, LicenceLimitGate>();
        services.AddScoped<LicenceWriteInterceptor>();
        return services;
    }
}
