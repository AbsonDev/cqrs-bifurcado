using System.Reflection;
using CqrsBifurcado.Api.Commands;
using CqrsBifurcado.Api.Queries;

namespace CqrsBifurcado.Api.Dispatchers;

public static class CqrsRegistration
{
    /// <summary>
    /// Varre o assembly e registra todo handler de command/query no container.
    /// O dispatcher resolve o handler pela interface genérica na hora da chamada.
    /// </summary>
    public static IServiceCollection AddCqrs(this IServiceCollection services, Assembly assembly)
    {
        foreach (var type in assembly.GetTypes().Where(t => t is { IsInterface: false, IsAbstract: false }))
        {
            foreach (var iface in type.GetInterfaces())
            {
                if (iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(ICommandHandler<,>))
                    services.AddSingleton(iface, type);

                if (iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(IQueryHandler<,>))
                    services.AddSingleton(iface, type);
            }
        }

        services.AddSingleton<ICommandDispatcher, CommandDispatcher>();
        services.AddSingleton<IQueryDispatcher, QueryDispatcher>();
        return services;
    }
}
