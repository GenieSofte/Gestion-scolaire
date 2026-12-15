using System;

namespace GenieSoft.Client.Composition;

/// <summary>
/// Porte d'accès unique au conteneur applicatif. Posée une seule fois dans
/// App.OnFrameworkInitializationCompleted(), avant toute construction de
/// ViewModel — voir EnregistrementServices pour ce qui y est enregistré.
/// </summary>
public static class ConteneurApplication
{
    private static IServiceProvider? _fournisseur;

    public static IServiceProvider Fournisseur
        => _fournisseur ?? throw new InvalidOperationException(
            "ConteneurApplication.Initialiser doit être appelé avant toute résolution de service.");

    public static void Initialiser(IServiceProvider fournisseur) => _fournisseur = fournisseur;

    /// <summary>Un service facultatif : null si le conteneur n'est pas prêt (tests) ou si le service n'est pas enregistré.</summary>
    public static T? Facultatif<T>() where T : class => _fournisseur?.GetService(typeof(T)) as T;
}
