using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;

namespace GenieSoft.Client.Tests.Parametres;

/// <summary>Faux dépôts et doubles partagés par les tests de l'onglet Identité (RAPPORT.md §93).</summary>
internal sealed class FauxEtablissement : IEtablissementRepository
{
    /// <summary>Régions de la fiche du Niger (référentiel des pays, RAPPORT.md §127.10).</summary>
    public static readonly IReadOnlyList<string> RegionsNiger = ["Agadez", "Diffa", "Dosso", "Maradi", "Niamey", "Tahoua", "Tillabéri", "Zinder"];

    public EtablissementApiDto Etablissement { get; set; } = new(
        Guid.NewGuid(), "Complexe Scolaire Le Sahel", SecteurApi.Prive, "Niamey", "Niamey", "+22790000000", "contact@sahel.ne",
        null, "Amadou Sahel", "Directeur", null, 10m, 5, 60, true, true,
        "Niger", RegionsNiger, "#E05206;#FFFFFF;#0DB02B", "D.R.E.S", "République du Niger", "Fraternité – Travail – Progrès",
        "Ministère de l'Éducation Nationale", "Ministère de l'Enseignement Professionnel et Technique", "D.R.E.S / Niamey");

    /// <summary>Si renseigné, la lecture échoue avec cette exception.</summary>
    public Exception? EchecLecture { get; set; }

    /// <summary>Si renseigné, l'écriture échoue avec cette exception.</summary>
    public Exception? EchecEcriture { get; set; }

    public List<ModifierIdentiteEtablissementApiRequest> Modifications { get; } = [];

    public ModifierIdentiteEtablissementApiRequest? DerniereModification => Modifications.LastOrDefault();

    public int NombreLectures { get; private set; }

    public Task<EtablissementApiDto> ObtenirEtablissementAsync(CancellationToken ct)
    {
        NombreLectures++;
        return EchecLecture is { } e ? Task.FromException<EtablissementApiDto>(e) : Task.FromResult(Etablissement);
    }

    public Task ModifierIdentiteAsync(ModifierIdentiteEtablissementApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e)
        {
            return Task.FromException(e);
        }

        Modifications.Add(requete);
        Etablissement = Etablissement with
        {
            Nom = requete.Nom, Ville = requete.Ville, Region = requete.Region, Telephone = requete.Telephone, Email = requete.Email,
            LogoUrl = requete.LogoUrl, NomSignataire = requete.NomSignataire, FonctionSignataire = requete.FonctionSignataire,
            NumeroAgrement = requete.NumeroAgrement,
        };
        if (requete.CouleurCarte is { } couleur)
        {
            Etablissement = Etablissement with { CouleurCarte = couleur };
        }

        if (requete.Mentions is { } mentions)
        {
            Etablissement = Etablissement with
            {
                IntituleEtat = mentions.IntituleEtat, DeviseNationale = mentions.DeviseNationale, MinistereGeneral = mentions.MinistereGeneral,
                MinistereProfessionnel = mentions.MinistereProfessionnel, DirectionRegionale = mentions.DirectionRegionale,
            };
        }

        return Task.CompletedTask;
    }

    /// <summary>Si renseigné, l'écriture des réglages académiques échoue avec cette exception.</summary>
    public Exception? EchecEcritureAcademique { get; set; }

    public List<ModifierParametresAcademiquesEtablissementApiRequest> ModificationsAcademiques { get; } = [];

    public ModifierParametresAcademiquesEtablissementApiRequest? DerniereModificationAcademique => ModificationsAcademiques.LastOrDefault();

    public Task ModifierParametresAcademiquesAsync(ModifierParametresAcademiquesEtablissementApiRequest requete, CancellationToken ct)
    {
        if (EchecEcritureAcademique is { } e)
        {
            return Task.FromException(e);
        }

        ModificationsAcademiques.Add(requete);
        Etablissement = Etablissement with
        {
            SeuilMoyennePassage = requete.SeuilMoyennePassage, DelaiJustificationAbsenceJours = requete.DelaiJustificationAbsenceJours,
            CapaciteMaxClasse = requete.CapaciteMaxClasse, BlocageBulletinSiImpaye = requete.BlocageBulletinSiImpaye,
            GenerationMatriculeAutomatique = requete.GenerationMatriculeAutomatique,
            NoteConduiteParDefaut = requete.NoteConduiteParDefaut,
        };
        return Task.CompletedTask;
    }
}

internal sealed class FauxTypesEnseignement : IEtablissementTypeEnseignementRepository
{
    private readonly List<TypeEnseignementActifApiDto> _actifs = [];

    public Exception? EchecActivation { get; set; }

    public Exception? EchecLecture { get; set; }

    public List<TypeEnseignementApi> Activations { get; } = [];

    public void Preactiver(TypeEnseignementApi type, DateTime? date = null) =>
        _actifs.Add(new TypeEnseignementActifApiDto(Guid.NewGuid(), type, date ?? new DateTime(2026, 10, 12, 12, 0, 0, DateTimeKind.Utc)));

    public Task<IReadOnlyList<TypeEnseignementActifApiDto>> ObtenirTypesEnseignementActifsAsync(CancellationToken ct) =>
        EchecLecture is { } e
            ? Task.FromException<IReadOnlyList<TypeEnseignementActifApiDto>>(e)
            : Task.FromResult<IReadOnlyList<TypeEnseignementActifApiDto>>(_actifs.ToList());

    public Task<Guid> ActiverTypeEnseignementAsync(ActiverTypeEnseignementApiRequest requete, CancellationToken ct)
    {
        if (EchecActivation is { } e)
        {
            return Task.FromException<Guid>(e);
        }

        Activations.Add(requete.TypeEnseignement);
        var dto = new TypeEnseignementActifApiDto(Guid.NewGuid(), requete.TypeEnseignement, DateTime.UtcNow);
        _actifs.Add(dto);
        return Task.FromResult(dto.Id);
    }
}

internal sealed class FauxCycles : IEtablissementCycleActifRepository
{
    private readonly List<EtablissementCycleActifApiDto> _actifs = [];

    public Exception? EchecActivation { get; set; }

    public Exception? EchecLecture { get; set; }

    public List<CycleApi> Activations { get; } = [];

    public void Preactiver(CycleApi cycle, DateTime? date = null) =>
        _actifs.Add(new EtablissementCycleActifApiDto(Guid.NewGuid(), cycle, date ?? new DateTime(2026, 10, 12, 12, 0, 0, DateTimeKind.Utc)));

    public Task<IReadOnlyList<EtablissementCycleActifApiDto>> ObtenirCyclesActifsAsync(CancellationToken ct) =>
        EchecLecture is { } e
            ? Task.FromException<IReadOnlyList<EtablissementCycleActifApiDto>>(e)
            : Task.FromResult<IReadOnlyList<EtablissementCycleActifApiDto>>(_actifs.ToList());

    public Task<Guid> ActiverCycleAsync(ActiverCycleApiRequest requete, CancellationToken ct)
    {
        if (EchecActivation is { } e)
        {
            return Task.FromException<Guid>(e);
        }

        Activations.Add(requete.Cycle);
        var dto = new EtablissementCycleActifApiDto(Guid.NewGuid(), requete.Cycle, DateTime.UtcNow);
        _actifs.Add(dto);
        return Task.FromResult(dto.Id);
    }
}

/// <summary>Répond aux vérifications de mot de passe dans l'ordre où on les lui prépare, et garde la trace des mots de passe reçus.</summary>
internal sealed class FauxReverification : IServiceReverificationMotDePasse
{
    private readonly Queue<ResultatReverification> _reponses = new();

    public List<string> MotsDePasseRecus { get; } = [];

    public Exception? Echec { get; set; }

    public FauxReverification Repondre(params ResultatReverification[] reponses)
    {
        foreach (var reponse in reponses) _reponses.Enqueue(reponse);
        return this;
    }

    public Task<ResultatReverification> VerifierAsync(string motDePasse, CancellationToken ct)
    {
        MotsDePasseRecus.Add(motDePasse);
        if (Echec is { } e) return Task.FromException<ResultatReverification>(e);
        var reponse = _reponses.Count > 0 ? _reponses.Dequeue() : new ResultatReverification(StatutReverification.Valide);
        return Task.FromResult(reponse);
    }
}

/// <summary>Remplace le ServiceModal : n'ouvre aucune fenêtre, mémorise le ViewModel reçu et renvoie le résultat préparé.</summary>
internal sealed class FauxServiceModal : IServiceModal
{
    public object? ModalActif => null;

    public object? DerniereModale { get; private set; }

    public int NombreOuvertures { get; private set; }

    /// <summary>Résultat renvoyé à l'appelant (null = l'utilisateur a annulé).</summary>
    public object? Resultat { get; set; }

    /// <summary>Si renseigné, <c>OuvrirAsync</c> lève cette exception (ex. une autre modale est déjà ouverte).</summary>
    public Exception? Echec { get; set; }

    public Task<TResult?> OuvrirAsync<TResult>(ModalViewModelBase<TResult> viewModel)
    {
        NombreOuvertures++;
        DerniereModale = viewModel;
        if (Echec is { } e) throw e;
        // null = l'utilisateur a annulé : on renvoie la valeur par défaut (un cast direct d'un null vers un type valeur lèverait).
        return Task.FromResult(Resultat is null ? default : (TResult?)Resultat);
    }

    /// <summary>Réponse donnée aux demandes de confirmation (true = « oui, quitter »).</summary>
    public bool ReponseConfirmation { get; set; }

    public List<(string Titre, string Message, string TexteConfirmer, string TexteAnnuler, bool Destructif)> Confirmations { get; } = [];

    /// <summary>Exception levée par l'action confirmée (le vrai modal l'affiche en restant ouvert, donc ConfirmerAsync renvoie false).</summary>
    public Exception? DerniereErreurAction { get; private set; }

    public async Task<bool> ConfirmerAsync(string titre, string message, Func<CancellationToken, Task> actionSiConfirme,
        string texteConfirmer = "Confirmer", string texteAnnuler = "Annuler", bool destructif = false)
    {
        Confirmations.Add((titre, message, texteConfirmer, texteAnnuler, destructif));
        if (Echec is { } e) throw e;
        if (!ReponseConfirmation) return false;

        // Comme le vrai ConfirmationViewModel : l'action n'est exécutée QUE si l'utilisateur confirme, et un échec laisse la modale ouverte.
        try
        {
            await actionSiConfirme(CancellationToken.None);
            return true;
        }
        catch (Exception ex)
        {
            DerniereErreurAction = ex;
            return false;
        }
    }
}
