using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Eleves;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Client.Tests;

/// <summary>Fakes partagés par les tests de la Fiche Élève (RAPPORT.md §106). Chaque lecture de <see cref="FauxServiceFicheEleve"/> peut être remplacée ou mise en échec,
/// ce qui permet de prouver qu'une section en panne n'entraîne aucune autre.</summary>
internal sealed class FauxServiceFicheEleve : IServiceFicheEleve
{
    public EleveApiDto? Eleve { get; set; }
    public ScolariteEleve Scolarite { get; set; } = new(null, null, null, null, []);
    public List<TuteurFiche> Tuteurs { get; set; } = [];
    public List<TuteurLiable> TuteursLiables { get; set; } = [];
    public List<DocumentFiche> Documents { get; set; } = [];
    public FinancesEleve Finances { get; set; } = new([], []);
    public List<PeriodeFiche> Periodes { get; set; } = [];
    public NotesEleve Notes { get; set; } = new(null, []);
    public PresencesEleve Presences { get; set; } = new(0, 0, 0, 0, 0, [], []);
    public StatutDossier Statut { get; set; } = new(Guid.NewGuid(), "Actif", true, null, []);
    public SignauxEleve Signaux { get; set; } = new(0, [], false);
    public ResumeAvantArchivage Resume { get; set; } = new("3ème A", 0m);

    /// <summary>Noms des lectures à mettre en échec (« Notes », « Finances »…).</summary>
    public HashSet<string> Pannes { get; } = [];

    /// <summary>Nombre d'appels par lecture (pour vérifier le chargement paresseux).</summary>
    public Dictionary<string, int> Appels { get; } = [];

    public Guid? DernierePeriodeNotes { get; private set; }
    public PeriodeFiche? DernierePeriodePresences { get; private set; }
    public string? DernierTermeTuteurs { get; private set; }

    private T Lire<T>(string nom, T valeur)
    {
        Appels[nom] = Appels.GetValueOrDefault(nom) + 1;
        if (Pannes.Contains(nom))
        {
            throw new InvalidOperationException($"Panne simulée : {nom} (détail technique qui ne doit JAMAIS atteindre l'utilisateur)");
        }

        return valeur;
    }

    public Task<EleveApiDto?> ObtenirEleveAsync(Guid eleveId, CancellationToken ct) => Task.FromResult(Lire("Eleve", Eleve));
    public Task<ScolariteEleve> ObtenirScolariteAsync(Guid eleveId, CancellationToken ct) => Task.FromResult(Lire("Scolarite", Scolarite));
    public Task<IReadOnlyList<TuteurFiche>> ObtenirTuteursAsync(Guid eleveId, CancellationToken ct) => Task.FromResult<IReadOnlyList<TuteurFiche>>(Lire("Tuteurs", Tuteurs));

    public Task<IReadOnlyList<TuteurLiable>> ObtenirTuteursLiablesAsync(Guid eleveId, string? terme, CancellationToken ct)
    {
        DernierTermeTuteurs = terme;
        return Task.FromResult<IReadOnlyList<TuteurLiable>>(Lire("TuteursLiables", TuteursLiables));
    }

    public Task<IReadOnlyList<DocumentFiche>> ObtenirDocumentsAsync(Guid eleveId, CancellationToken ct) => Task.FromResult<IReadOnlyList<DocumentFiche>>(Lire("Documents", Documents));

    public Task DefinirPieceFournieAsync(Guid eleveId, Guid typeDocumentId, bool fournie, CancellationToken ct)
    {
        Lire("DefinirPiece", 0);
        Documents = [.. Documents.Select(d => d.TypeDocumentId == typeDocumentId
            ? d with { Fourni = fournie, FourniLe = fournie ? new DateTime(2026, 9, 12) : null, FourniPar = fournie ? "Aïcha Moussa" : null }
            : d)];
        return Task.CompletedTask;
    }
    public Task<FinancesEleve> ObtenirFinancesAsync(Guid eleveId, CancellationToken ct) => Task.FromResult(Lire("Finances", Finances));
    public Task<IReadOnlyList<PeriodeFiche>> ObtenirPeriodesAsync(Guid eleveId, CancellationToken ct) => Task.FromResult<IReadOnlyList<PeriodeFiche>>(Lire("Periodes", Periodes));

    public Task<NotesEleve> ObtenirNotesAsync(Guid eleveId, Guid periodeId, CancellationToken ct)
    {
        DernierePeriodeNotes = periodeId;
        return Task.FromResult(Lire("Notes", Notes));
    }

    public Task<PresencesEleve> ObtenirPresencesAsync(Guid eleveId, PeriodeFiche? periode, CancellationToken ct)
    {
        DernierePeriodePresences = periode;
        return Task.FromResult(Lire("Presences", Presences));
    }

    public Task<StatutDossier> ObtenirStatutAsync(Guid eleveId, CancellationToken ct) => Task.FromResult(Lire("Statut", Statut));
    public Task<SignauxEleve> ObtenirSignauxAsync(Guid eleveId, CancellationToken ct) => Task.FromResult(Lire("Signaux", Signaux));
    public Task<ResumeAvantArchivage> ObtenirResumeAvantArchivageAsync(Guid eleveId, CancellationToken ct) => Task.FromResult(Lire("Resume", Resume));
}

internal sealed class FauxEleveRepositoryFiche : IEleveRepository
{
    public List<(Guid EleveId, Guid StatutId)> ChangementsStatut { get; } = [];
    public List<(Guid EleveId, ModifierEleveApiRequest Requete)> Modifications { get; } = [];
    public Exception? EchecChangementStatut { get; set; }

    /// <summary>Appelé après chaque changement de statut réussi (permet au fake de service de refléter le nouvel état).</summary>
    public Action<Guid, Guid>? ApresChangementStatut { get; set; }

    /// <summary>Appelé après chaque modification réussie (permet au fake de service de refléter le nouvel état).</summary>
    public Action<Guid, ModifierEleveApiRequest>? ApresModification { get; set; }

    public Task<IReadOnlyList<EleveApiDto>> ObtenirElevesAsync(CancellationToken ct) => throw new NotSupportedException();
    public Task<Guid> CreerEleveAsync(CreerEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

    public Task ChangerStatutAsync(Guid eleveId, Guid nouveauStatutId, CancellationToken ct)
    {
        if (EchecChangementStatut is not null) throw EchecChangementStatut;
        ChangementsStatut.Add((eleveId, nouveauStatutId));
        ApresChangementStatut?.Invoke(eleveId, nouveauStatutId);
        return Task.CompletedTask;
    }

    public Task ModifierEleveAsync(Guid eleveId, ModifierEleveApiRequest requete, CancellationToken ct)
    {
        Modifications.Add((eleveId, requete));
        ApresModification?.Invoke(eleveId, requete);
        return Task.CompletedTask;
    }
}

internal sealed class FauxStatutEleveRepositoryFiche(params StatutEleveApiDto[] statuts) : IStatutEleveRepository
{
    public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(statuts);
    public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
}

internal sealed class FauxTuteurRepositoryFiche : ITuteurRepository
{
    public Task<IReadOnlyList<TuteurApiDto>> ObtenirTuteursAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<TuteurApiDto>>([]);
    public Task<Guid> CreerTuteurAsync(CreerTuteurApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
}

internal sealed class FauxEleveTuteurRepositoryFiche : IEleveTuteurRepository
{
    public List<CreerEleveTuteurApiRequest> Liens { get; } = [];
    public Exception? Echec { get; set; }

    public Task<IReadOnlyList<EleveTuteurApiDto>> ObtenirElevesTuteursAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<EleveTuteurApiDto>>([]);

    public Task<Guid> CreerEleveTuteurAsync(CreerEleveTuteurApiRequest requete, CancellationToken ct)
    {
        if (Echec is not null) throw Echec;
        Liens.Add(requete);
        return Task.FromResult(Guid.NewGuid());
    }
}

internal sealed class FauxPresenceRepositoryFiche : IPresenceRepository
{
    public List<(Guid Id, JustifierPresenceApiRequest Requete)> Justifications { get; } = [];

    public Task<IReadOnlyList<PresenceApiDto>> ObtenirPresencesAsync(CancellationToken ct) => throw new NotSupportedException();
    public Task<Guid> CreerPresenceAsync(CreerPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
    public Task ModifierPresenceAsync(Guid id, ModifierPresenceApiRequest requete, CancellationToken ct) => throw new NotSupportedException();

    public Task JustifierAsync(Guid id, JustifierPresenceApiRequest requete, CancellationToken ct)
    {
        Justifications.Add((id, requete));
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<HistoriquePresenceApiDto>> ObtenirHistoriqueAsync(Guid presenceId, CancellationToken ct) => throw new NotSupportedException();
}

internal sealed class FausseServicePhotoFiche() : FauxServicePhotos(_ => "/photos/awa.jpg");

internal static class FicheEleveFabrique
{
    /// <summary>Consultation de toutes les sections (RAPPORT.md §148) : chaque section de la fiche exige désormais sa permission.</summary>
    internal static readonly string[] PermissionsConsultation =
        ["note.consulter", "presence.consulter", "tuteur.consulter", "paiement.consulter", "echeancier.consulter", "document_eleve.consulter"];

    public static readonly DateTime Aujourdhui = new(2026, 10, 15);

    public static EleveApiDto Eleve(Guid? id = null, bool actif = true, string? adresse = "Quartier Boukoki, Niamey") =>
        new(id ?? Guid.NewGuid(), "NE-0042", "Awa", "Kader", Guid.NewGuid(), actif, "Féminin", new DateTime(2012, 4, 9),
            "Niamey", "École Bonkaney 2", "awa.jpg", adresse);

    public static EleveLigne Ligne(EleveApiDto dto) =>
        new(dto.Id, dto.Prenom, dto.Nom, dto.NumeroMatricule, dto.Actif, dto.DateNaissance ?? default, dto.Sexe,
            dto.LieuNaissance, dto.EtablissementPrecedent, dto.PhotoNomFichier, dto.Adresse);

    /// <summary>Construit une fiche prête : session ouverte, élève transmis, lecture initiale terminée.</summary>
    public static async Task<(ElevesFicheViewModel Vm, FauxServiceFicheEleve Service, FauxEleveRepositoryFiche Eleves, EleveApiDto Dto)> CreerAsync(
        Action<FauxServiceFicheEleve>? preparer = null, bool actif = true, StatutEleveApiDto[]? statuts = null, string[]? permissions = null)
    {
        // La fiche crée un service API qui lit la configuration du poste : sans elle, un test lancé seul échoue.
        GenieSoft.Client.Tests.Services.ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        SessionUtilisateur.Fermer();
        SessionUtilisateur.Ouvrir("jeton-test", Guid.NewGuid(), "Test", permissions ?? PermissionsConsultation);
        var dto = Eleve(actif: actif);
        // Le statut lu doit être cohérent avec l'identité : un élève archivé a un statut inactif (les deux sources alimentent ActifAffiche).
        var service = new FauxServiceFicheEleve { Eleve = dto, Statut = new StatutDossier(Guid.NewGuid(), actif ? "Actif" : "Transféré", actif, null, []) };
        preparer?.Invoke(service);
        var eleves = new FauxEleveRepositoryFiche();
        ContexteFicheEleve.Prochain = Ligne(dto);
        var vm = new ElevesFicheViewModel(
            service, eleves, new FauxStatutEleveRepositoryFiche(statuts ?? []), new FausseServicePhotoFiche(),
            new FauxTuteurRepositoryFiche(), new FauxEleveTuteurRepositoryFiche(), new FauxPresenceRepositoryFiche(), () => Aujourdhui);
        await vm.ChargementInitial;
        return (vm, service, eleves, dto);
    }

    public static void Nettoyer()
    {
        ContexteFicheEleve.Prochain = null;
        SessionUtilisateur.Fermer();
    }

    public static TuteurFiche Tuteur(string prenom = "Fatima", string nom = "Souleymane", bool urgence = true) =>
        new(Guid.NewGuid(), prenom, nom, "Mère", urgence, true, "+227 90 12 34 56", null, 1);

    public static EcheancierFiche Echeancier(string frais, decimal total, decimal paye, DateTime? echeance, decimal reduction = 0m) =>
        new(Guid.NewGuid(), frais, "Annuel", total, reduction, paye, Math.Max(0m, total - reduction - paye), echeance, paye > 0 ? Aujourdhui.AddDays(-20) : null, paye > 0 ? Guid.NewGuid() : null);

    public static StatutEleveApiDto StatutInactif(string code = "TRANSFERE", string libelle = "Transféré") => new(Guid.NewGuid(), code, libelle, true, false);
    public static StatutEleveApiDto StatutActif(string code = "ACTIF", string libelle = "Actif") => new(Guid.NewGuid(), code, libelle, true, true);

    public static PeriodeFiche Periode(string nom, DateTime debut, DateTime fin, bool enCours = false) => new(Guid.NewGuid(), nom, debut, fin, enCours);
}
