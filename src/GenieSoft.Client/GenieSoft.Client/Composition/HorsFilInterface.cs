using System;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.Composition;

/// <summary>Les méthodes « Async » de Microsoft.Data.Sqlite travaillent en réalité de façon synchrone : appelées depuis un écran,
/// toute lecture de la base gelait la fenêtre (jusqu'à 56 s mesurées sur Finances). Cette enveloppe lance chaque méthode
/// asynchrone d'un service local sur un fil de fond quand on l'appelle depuis le fil de l'interface ; le résultat revient
/// à l'écran comme avant (l'appelant attend toujours sa tâche). Rien ne change hors du fil de l'interface.</summary>
public class HorsFilInterface<T> : DispatchProxy where T : class
{
    private static readonly ConcurrentDictionary<Type, MethodInfo> Lanceurs = new();
    private static readonly MethodInfo LanceurGenerique = typeof(HorsFilInterface<T>).GetMethod(nameof(LancerAvecResultat), BindingFlags.NonPublic | BindingFlags.Static)!;
    private T _cible = null!;

    public static T Envelopper(T cible)
    {
        var proxy = Create<T, HorsFilInterface<T>>();
        ((HorsFilInterface<T>)(object)proxy)._cible = cible;
        return proxy;
    }

    protected override object? Invoke(MethodInfo? methode, object?[]? arguments)
    {
        ArgumentNullException.ThrowIfNull(methode);
        var type = methode.ReturnType;
        if (!typeof(Task).IsAssignableFrom(type) || !Dispatcher.UIThread.CheckAccess()) return Appeler(methode, arguments);

        Func<object?> appel = () => Appeler(methode, arguments);
        if (type == typeof(Task)) return Task.Run(() => (Task)appel()!);
        var lanceur = Lanceurs.GetOrAdd(type.GetGenericArguments()[0], r => LanceurGenerique.MakeGenericMethod(r));
        return lanceur.Invoke(null, [appel]);
    }

    private static Task<TResultat> LancerAvecResultat<TResultat>(Func<object?> appel) => Task.Run(() => (Task<TResultat>)appel()!);

    private object? Appeler(MethodInfo methode, object?[]? arguments)
    {
        try
        {
            return methode.Invoke(_cible, arguments);
        }
        catch (TargetInvocationException e) when (e.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            throw;
        }
    }
}

public static class ServicesLocauxHorsFilInterface
{
    /// <summary>Enveloppe chaque service « *Local » (base du poste) : seulement pour l'application réelle, après
    /// <see cref="EnregistrementServices.AjouterServicesGenieSoft"/> ; les tests gardent les services nus.</summary>
    public static IServiceCollection ExecuterServicesLocauxHorsFilInterface(this IServiceCollection services)
    {
        for (var i = 0; i < services.Count; i++)
        {
            var descripteur = services[i];
            if (descripteur.ImplementationType is not { } implementation || !implementation.Name.EndsWith("Local", StringComparison.Ordinal) || !descripteur.ServiceType.IsInterface) continue;
            var envelopper = typeof(HorsFilInterface<>).MakeGenericType(descripteur.ServiceType).GetMethod("Envelopper")!;
            services[i] = ServiceDescriptor.Singleton(descripteur.ServiceType, fournisseur => envelopper.Invoke(null, [ActivatorUtilities.CreateInstance(fournisseur, implementation)])!);
        }
        return services;
    }
}
