using MES.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MES.Serialization;

public static class DependencyInjection
{
    /// <summary>
    /// Registers serial number schemes (pattern, reset policy, unique numbers) per serial-controlled material and
    /// the rules for the level at which defects are logged (order or unit). Replaces the default numbering of the warehouse.
    /// </summary>
    public static IServiceCollection AddMesSerialization(this IServiceCollection services)
    {
        services.AddScoped<SerializationService>();
        services.AddScoped<ISerializationService>(provider => provider.GetRequiredService<SerializationService>());
        services.Replace(ServiceDescriptor.Scoped<ISerialNumberAllocator>(provider => provider.GetRequiredService<SerializationService>()));
        services.Replace(ServiceDescriptor.Scoped<IDefectGranularityResolver>(provider => provider.GetRequiredService<SerializationService>()));
        return services;
    }
}
