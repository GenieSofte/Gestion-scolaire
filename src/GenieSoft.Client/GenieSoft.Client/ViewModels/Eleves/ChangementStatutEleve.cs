using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Client.ViewModels.Eleves;

public enum IssueChangementStatut
{
    /// <summary>L'utilisateur a refermé la modale : rien n'a changé et rien n'est à annoncer.</summary>
    Annule,
    Reussi,
    Echec,
}

/// <summary>Résultat d'un archivage ou d'une réactivation, avec le message à montrer tel quel (succès ou échec, jamais technique).</summary>
public sealed record ResultatChangementStatut(IssueChangementStatut Issue, string? Message);

/// <summary>Archiver / Réactiver un élève (RAPPORT.md §106) : UNE implémentation partagée par le volet de la liste et la Fiche Élève. Avant, l'action était écrite deux fois (liste et fiche),
/// avec deux vocabulaires (« Archiver » / « Désactiver »), sans droit, sans motif et sans message de succès. Le résultat est rendu à l'appelant, qui l'affiche où il veut :
/// aucune erreur de réactivation ne passe plus par le canal « erreur de chargement » (qui remplaçait toute la liste).</summary>
public sealed class ChangementStatutEleve
{
    private readonly IEleveRepository _eleves;
    private readonly IStatutEleveRepository _statuts;
    private readonly IServiceFicheEleve _fiche;

    public ChangementStatutEleve(IEleveRepository eleves, IStatutEleveRepository statuts, IServiceFicheEleve fiche)
    {
        _eleves = eleves;
        _statuts = statuts;
        _fiche = fiche;
    }

    public async Task<ResultatChangementStatut> ArchiverAsync(EleveLigne eleve)
    {
        if (!GardeDroits.Autorise(CodesPermission.EleveChangerStatut))
        {
            return Echec(GardeDroits.MessageRefus("archiver un élève"));
        }

        StatutEleveApiDto[] motifs;
        try
        {
            motifs = (await _statuts.ObtenirStatutsElevesAsync(CancellationToken.None)).Where(s => !s.CompteCommeActif).ToArray();
        }
        catch (Exception)
        {
            return Echec($"{eleve.Nom} n'a pas pu être archivé : la liste des motifs n'a pas pu être lue. Réessayez.");
        }

        if (motifs.Length == 0)
        {
            return Echec($"{eleve.Nom} n'a pas pu être archivé : aucun statut inactif n'est configuré. Ajoutez-en un dans Paramètres > Académique > Statuts des élèves.");
        }

        // Le résumé est une information, pas une condition : s'il ne peut pas être lu, l'archivage reste possible.
        ResumeAvantArchivage? resume = null;
        try
        {
            resume = await _fiche.ObtenirResumeAvantArchivageAsync(eleve.Id, CancellationToken.None);
        }
        catch (Exception)
        {
            // volontairement ignoré
        }

        var modale = new ArchiverEleveViewModel(eleve, motifs, resume, _eleves);
        var archive = await ServiceModal.Instance.OuvrirAsync(modale);
        return archive == true
            ? new ResultatChangementStatut(IssueChangementStatut.Reussi,
                $"Le dossier de {eleve.Nom} a été archivé (motif : {modale.MotifRetenu}). Il peut être réactivé à tout moment.")
            : new ResultatChangementStatut(IssueChangementStatut.Annule, null);
    }

    public async Task<ResultatChangementStatut> ReactiverAsync(EleveLigne eleve)
    {
        if (!GardeDroits.Autorise(CodesPermission.EleveChangerStatut))
        {
            return Echec(GardeDroits.MessageRefus("réactiver un élève"));
        }

        try
        {
            var statuts = await _statuts.ObtenirStatutsElevesAsync(CancellationToken.None);
            // « ACTIF » est préféré (intention la plus claire) ; sinon tout statut qui compte comme actif fait l'affaire (§39.18).
            // Le filtre CompteCommeActif s'applique aux DEUX branches (bug du 2026-10-24) : un statut
            // nommé « ACTIF » mais mal configuré (case décochée dans Paramètres) ne doit jamais être
            // choisi — sans quoi la réactivation affiche un succès tout en laissant Eleve.Actif à false.
            var actif = statuts.FirstOrDefault(s => s.Code == "ACTIF" && s.CompteCommeActif) ?? statuts.FirstOrDefault(s => s.CompteCommeActif);
            if (actif is null)
            {
                return Echec($"{eleve.Nom} n'a pas pu être réactivé : aucun statut actif n'est configuré. Ajoutez-en un dans Paramètres > Académique > Statuts des élèves.");
            }

            await _eleves.ChangerStatutAsync(eleve.Id, actif.Id, CancellationToken.None);
            return new ResultatChangementStatut(IssueChangementStatut.Reussi, $"Le dossier de {eleve.Nom} est de nouveau actif.");
        }
        catch (Exception ex) when (ex is DomainException or AppelApiEchoueException)
        {
            return Echec($"{eleve.Nom} n'a pas pu être réactivé : {ex.Message}");
        }
        catch (Exception)
        {
            return Echec($"La réactivation de {eleve.Nom} n'a pas abouti. Aucune modification n'a été enregistrée. Réessayez.");
        }
    }

    private static ResultatChangementStatut Echec(string message) => new(IssueChangementStatut.Echec, message);
}
