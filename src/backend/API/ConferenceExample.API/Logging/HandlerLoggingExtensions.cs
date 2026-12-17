using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ConferenceExample.API.Logging;

public static class HandlerLoggingExtensions
{
    /// <summary>
    /// Puts <see cref="HandlerLoggingProxy"/> in front of every registered command, query and
    /// event handler. Call it after all <c>Add…Application</c> and <c>Add…Persistence</c>
    /// registrations. A handler is recognized by its interface: <c>I…Handler</c> that extends the
    /// <c>IHandler</c> of a bounded context.
    /// </summary>
    public static IServiceCollection AddHandlerLogging(this IServiceCollection services)
    {
        for (var i = 0; i < services.Count; i++)
        {
            var descriptor = services[i];
            if (!IsHandler(descriptor.ServiceType))
            {
                continue;
            }

            var implementationType = descriptor.ImplementationType
                ?? throw new InvalidOperationException(
                    $"{descriptor.ServiceType.Name} must be registered as AddScoped<I, Implementation>() "
                        + "so that its calls can be logged."
                );
            var serviceType = descriptor.ServiceType;

            services[i] = ServiceDescriptor.Describe(
                serviceType,
                provider =>
                    HandlerLoggingProxy.Create(
                        serviceType,
                        ActivatorUtilities.CreateInstance(provider, implementationType),
                        provider.GetRequiredService<ILoggerFactory>()
                    ),
                descriptor.Lifetime
            );
        }

        return services;
    }

    private static bool IsHandler(Type serviceType) =>
        serviceType is { IsInterface: true }
        && serviceType.Name.EndsWith("Handler", StringComparison.Ordinal)
        && serviceType
            .GetInterfaces()
            .Any(i => i.IsGenericType && i.Name.StartsWith("IHandler`", StringComparison.Ordinal));
}
