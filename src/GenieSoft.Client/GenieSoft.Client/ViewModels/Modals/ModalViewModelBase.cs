using System;

namespace GenieSoft.Client.ViewModels.Modals;

/// <summary>Contrat commun à tout ViewModel affiché dans le ModalHost
/// (Views/MainView.axaml) — voir docs/superpowers/specs/2026-09-18-modal-host-avalonia-design.md.
/// Le service qui ouvre la modal (<see cref="Services.IServiceModal"/>)
/// appelle <see cref="Rattacher"/> pour se brancher sur la fermeture ; le
/// ViewModel concret appelle <see cref="Fermer"/> depuis ses propres
/// commandes (Confirmer/Annuler, etc.) sans jamais connaître le service.</summary>
public abstract class ModalViewModelBase<TResult> : ViewModelBase
{
    private Action<TResult?>? _fermer;

    /// <summary>Appelé par <see cref="Services.ServiceModal"/> au moment de
    /// l'ouverture. Public : aucun <c>InternalsVisibleTo</c> n'existe entre
    /// ce projet et GenieSoft.Client.Tests (vérifié), et il n'y a rien
    /// d'autre à protéger ici.</summary>
    public void Rattacher(Action<TResult?> fermer) => _fermer = fermer;

    /// <summary>À appeler depuis une commande du ViewModel concret pour
    /// signaler la fermeture et transmettre le résultat à l'appelant.
    /// Efface <see cref="_fermer"/> après l'avoir invoqué (revue finale,
    /// Fix 4) : un double appel hypothétique (ex. deux commandes déclenchées
    /// avant qu'IsEnabled ne se propage) devient un no-op silencieux plutôt
    /// que d'invoquer un délégué obsolète une seconde fois — ce qui, côté
    /// ServiceModal, retomberait de toute façon sur TrySetResult (voir
    /// ServiceModal.OuvrirAsync) plutôt que sur une exception.</summary>
    protected void Fermer(TResult? resultat)
    {
        var fermer = _fermer;
        _fermer = null;
        fermer?.Invoke(resultat);
    }
}
