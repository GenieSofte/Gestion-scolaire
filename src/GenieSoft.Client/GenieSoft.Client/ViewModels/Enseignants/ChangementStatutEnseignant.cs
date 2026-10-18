using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Enseignants;

/// <summary>Archiver / Réactiver un enseignant (RAPPORT.md §108) : UNE implémentation partagée par la liste des enseignants et la Fiche Enseignant. Avant, l'action était écrite deux fois
/// (« Désactiver l'enseignant » dans le menu « … » de chacune), avec une icône de corbeille, sans droit, sans conséquence annoncée et sans message de succès. Le résultat est rendu à
/// l'appelant, qui l'affiche où il veut (<see cref="ResultatChangementStatut"/>, partagé avec la Fiche Élève).</summary>
public sealed class ChangementStatutEnseignant
{
    private readonly IEnseignantRepository _enseignants;
    private readonly IServiceFicheEnseignant _fiche;
    private readonly Func<DateTime> _aujourdHui;

    public ChangementStatutEnseignant(IEnseignantRepository enseignants, IServiceFicheEnseignant fiche, Func<DateTime>? aujourdHui = null)
    {
        _enseignants = enseignants;
        _fiche = fiche;
        _aujourdHui = aujourdHui ?? (() => DateTime.Today);
    }

    public async Task<ResultatChangementStatut> ArchiverAsync(EnseignantLigne enseignant)
    {
        if (!GardeDroits.Autorise(CodesPermission.EnseignantDesactiver))
        {
            return Echec(GardeDroits.MessageRefus("archiver un enseignant"));
        }

        // Les constats sont une information, pas une condition : s'ils ne peuvent pas être lus, l'archivage reste possible.
        IReadOnlyList<string> constats = [];
        try
        {
            var annees = await _fiche.ObtenirAnneesAsync(CancellationToken.None);
            var courante = PresentationFicheEnseignant.AnneeEnCours(annees, _aujourdHui());
            var signaux = await _fiche.ObtenirSignauxAsync(enseignant.Id, courante is null ? [] : [courante.Id], _aujourdHui(), CancellationToken.None);
            constats = PresentationFicheEnseignant.ConstatsArchivage(signaux, courante?.Libelle);
        }
        catch (Exception)
        {
            // volontairement ignoré
        }

        var modale = new ArchiverEnseignantViewModel(enseignant, constats, _enseignants);
        var archive = await ServiceModal.Instance.OuvrirAsync(modale);
        return archive == true
            ? new ResultatChangementStatut(IssueChangementStatut.Reussi,
                $"Le dossier de {enseignant.Nom} a été archivé. Il reste consultable et peut être réactivé à tout moment.")
            : new ResultatChangementStatut(IssueChangementStatut.Annule, null);
    }

    public async Task<ResultatChangementStatut> ReactiverAsync(EnseignantLigne enseignant)
    {
        if (!GardeDroits.Autorise(CodesPermission.EnseignantDesactiver))
        {
            return Echec(GardeDroits.MessageRefus("réactiver un enseignant"));
        }

        try
        {
            await _enseignants.ChangerStatutActifEnseignantAsync(enseignant.Id, true, CancellationToken.None);
            return new ResultatChangementStatut(IssueChangementStatut.Reussi, $"Le dossier de {enseignant.Nom} est de nouveau actif.");
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException)
        {
            return Echec($"{enseignant.Nom} n'a pas pu être réactivé : {ex.Message}");
        }
        catch (Exception)
        {
            return Echec($"La réactivation de {enseignant.Nom} n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez.");
        }
    }

    private static ResultatChangementStatut Echec(string message) => new(IssueChangementStatut.Echec, message);
}
