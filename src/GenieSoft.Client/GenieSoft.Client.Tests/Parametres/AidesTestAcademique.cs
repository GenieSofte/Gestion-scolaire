using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;

namespace GenieSoft.Client.Tests.Parametres;

/// <summary>Faux dépôts partagés par les tests de l'onglet Académique (RAPPORT.md §96, Phase 1). Chacun garde ses données en mémoire,
/// reproduit la création/modification/archivage et peut simuler un échec de lecture ou d'écriture.</summary>
internal sealed class FauxAnnees : IAnneeScolaireRepository
{
    public List<AnneeScolaireApiDto> Annees { get; } = [];

    public Exception? EchecLecture { get; set; }

    public Exception? EchecEcriture { get; set; }

    public List<Guid> Archivees { get; } = [];

    public int NombreLectures { get; private set; }

    public Task<IReadOnlyList<AnneeScolaireApiDto>> ObtenirAnneesScolairesAsync(CancellationToken ct)
    {
        NombreLectures++;
        return EchecLecture is { } e ? Task.FromException<IReadOnlyList<AnneeScolaireApiDto>>(e) : Task.FromResult<IReadOnlyList<AnneeScolaireApiDto>>(Annees.ToList());
    }

    public Task<Guid> CreerAnneeScolaireAsync(CreerAnneeScolaireApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException<Guid>(e);
        var dto = new AnneeScolaireApiDto(Guid.NewGuid(), requete.Libelle, requete.DateDebut, requete.DateFin);
        Annees.Add(dto);
        return Task.FromResult(dto.Id);
    }

    public Task ModifierAnneeScolaireAsync(Guid anneeScolaireId, ModifierAnneeScolaireApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        var index = Annees.FindIndex(a => a.Id == anneeScolaireId);
        Annees[index] = Annees[index] with { Libelle = requete.Libelle, DateDebut = requete.DateDebut, DateFin = requete.DateFin };
        return Task.CompletedTask;
    }

    public Task ArchiverAnneeScolaireAsync(Guid anneeScolaireId, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Archivees.Add(anneeScolaireId);
        Annees.RemoveAll(a => a.Id == anneeScolaireId);
        return Task.CompletedTask;
    }
}

internal sealed class FauxPeriodes : IPeriodeNotationRepository
{
    public List<PeriodeNotationApiDto> Periodes { get; } = [];

    public Exception? EchecLecture { get; set; }

    public Exception? EchecEcriture { get; set; }

    /// <summary>Si renseigné, la N-ième création (à partir de 1) échoue avec <see cref="EchecEcriture"/> : simule une génération interrompue.</summary>
    public int? EchouerALaCreationNumero { get; set; }

    private int _creations;

    public List<Guid> Archivees { get; } = [];

    public Task<IReadOnlyList<PeriodeNotationApiDto>> ObtenirPeriodesNotationAsync(CancellationToken ct) =>
        EchecLecture is { } e ? Task.FromException<IReadOnlyList<PeriodeNotationApiDto>>(e) : Task.FromResult<IReadOnlyList<PeriodeNotationApiDto>>(Periodes.ToList());

    public Task<Guid> CreerPeriodeNotationAsync(CreerPeriodeNotationApiRequest requete, CancellationToken ct)
    {
        _creations++;
        if (EchecEcriture is { } e && (EchouerALaCreationNumero is null || EchouerALaCreationNumero == _creations)) return Task.FromException<Guid>(e);
        var dto = new PeriodeNotationApiDto(Guid.NewGuid(), requete.AnneeScolaireId, requete.Nom, requete.DateDebut, requete.DateFin, false, false);
        Periodes.Add(dto);
        return Task.FromResult(dto.Id);
    }

    public Task ModifierPeriodeNotationAsync(Guid periodeNotationId, ModifierPeriodeNotationApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        var index = Periodes.FindIndex(p => p.Id == periodeNotationId);
        Periodes[index] = Periodes[index] with { Nom = requete.Nom, DateDebut = requete.DateDebut, DateFin = requete.DateFin };
        return Task.CompletedTask;
    }

    public Task ArchiverPeriodeNotationAsync(Guid periodeNotationId, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Archivees.Add(periodeNotationId);
        Periodes.RemoveAll(p => p.Id == periodeNotationId);
        return Task.CompletedTask;
    }
}

internal sealed class FauxNiveaux : INiveauClasseRepository
{
    public List<NiveauClasseApiDto> Niveaux { get; } = [];

    public Exception? EchecLecture { get; set; }

    public Exception? EchecEcriture { get; set; }

    public List<Guid> Archives { get; } = [];

    public Task<IReadOnlyList<NiveauClasseApiDto>> ObtenirNiveauxClassesAsync(CancellationToken ct) =>
        EchecLecture is { } e ? Task.FromException<IReadOnlyList<NiveauClasseApiDto>>(e) : Task.FromResult<IReadOnlyList<NiveauClasseApiDto>>(Niveaux.ToList());

    public Task<Guid> CreerNiveauClasseAsync(CreerNiveauClasseApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException<Guid>(e);
        var dto = new NiveauClasseApiDto(Guid.NewGuid(), requete.Nom, requete.Cycle, requete.TypeExamenAssocie);
        Niveaux.Add(dto);
        return Task.FromResult(dto.Id);
    }

    public Task ModifierNiveauClasseAsync(Guid niveauClasseId, ModifierNiveauClasseApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        var index = Niveaux.FindIndex(n => n.Id == niveauClasseId);
        Niveaux[index] = Niveaux[index] with { Nom = requete.Nom, TypeExamenAssocie = requete.TypeExamenAssocie };
        return Task.CompletedTask;
    }

    public Task ArchiverNiveauClasseAsync(Guid niveauClasseId, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Archives.Add(niveauClasseId);
        Niveaux.RemoveAll(n => n.Id == niveauClasseId);
        return Task.CompletedTask;
    }
}

internal sealed class FauxTypesEvaluation : ITypeEvaluationRepository
{
    public List<TypeEvaluationApiDto> Types { get; } = [];

    public Exception? EchecLecture { get; set; }

    public Exception? EchecEcriture { get; set; }

    public List<Guid> Archives { get; } = [];

    public Task<IReadOnlyList<TypeEvaluationApiDto>> ObtenirTypesEvaluationAsync(CancellationToken ct) =>
        EchecLecture is { } e ? Task.FromException<IReadOnlyList<TypeEvaluationApiDto>>(e) : Task.FromResult<IReadOnlyList<TypeEvaluationApiDto>>(Types.ToList());

    public Task<Guid> CreerTypeEvaluationAsync(CreerTypeEvaluationApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException<Guid>(e);
        var dto = new TypeEvaluationApiDto(Guid.NewGuid(), requete.Code, requete.Libelle, Systeme: false);
        Types.Add(dto);
        return Task.FromResult(dto.Id);
    }

    public Task ModifierTypeEvaluationAsync(Guid typeEvaluationId, ModifierTypeEvaluationApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        var index = Types.FindIndex(t => t.Id == typeEvaluationId);
        Types[index] = Types[index] with { Libelle = requete.Libelle };
        return Task.CompletedTask;
    }

    public Task ArchiverTypeEvaluationAsync(Guid typeEvaluationId, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Archives.Add(typeEvaluationId);
        Types.RemoveAll(t => t.Id == typeEvaluationId);
        return Task.CompletedTask;
    }
}

internal sealed class FauxTypesFilieres : ITypeFiliereRepository
{
    public List<TypeFiliereApiDto> Types { get; } = [];

    public Exception? EchecLecture { get; set; }

    public Exception? EchecEcriture { get; set; }

    public Task<IReadOnlyList<TypeFiliereApiDto>> ObtenirTypesFilieresAsync(CancellationToken ct) =>
        EchecLecture is { } e ? Task.FromException<IReadOnlyList<TypeFiliereApiDto>>(e) : Task.FromResult<IReadOnlyList<TypeFiliereApiDto>>(Types.ToList());

    public Task<Guid> CreerTypeFiliereAsync(CreerTypeFiliereApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException<Guid>(e);
        var dto = new TypeFiliereApiDto(Guid.NewGuid(), requete.Code, requete.Nom, Systeme: false);
        Types.Add(dto);
        return Task.FromResult(dto.Id);
    }
}

internal sealed class FauxFilieres : IFiliereRepository
{
    public List<FiliereApiDto> Filieres { get; } = [];

    public Exception? EchecLecture { get; set; }

    public Exception? EchecEcriture { get; set; }

    public List<Guid> Archivees { get; } = [];

    public Task<IReadOnlyList<FiliereApiDto>> ObtenirFilieresAsync(CancellationToken ct) =>
        EchecLecture is { } e ? Task.FromException<IReadOnlyList<FiliereApiDto>>(e) : Task.FromResult<IReadOnlyList<FiliereApiDto>>(Filieres.ToList());

    public Task<Guid> CreerFiliereAsync(CreerFiliereApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException<Guid>(e);
        var dto = new FiliereApiDto(Guid.NewGuid(), requete.Nom, requete.TypeFiliereId);
        Filieres.Add(dto);
        return Task.FromResult(dto.Id);
    }

    public Task ModifierFiliereAsync(Guid filiereId, ModifierFiliereApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        var index = Filieres.FindIndex(f => f.Id == filiereId);
        Filieres[index] = Filieres[index] with { Nom = requete.Nom };
        return Task.CompletedTask;
    }

    public Task ArchiverFiliereAsync(Guid filiereId, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Archivees.Add(filiereId);
        Filieres.RemoveAll(f => f.Id == filiereId);
        return Task.CompletedTask;
    }
}

internal sealed class FauxStatutsEleves : IStatutEleveRepository
{
    public List<StatutEleveApiDto> Statuts { get; } = [];

    public Exception? EchecLecture { get; set; }

    public Exception? EchecEcriture { get; set; }

    public Task<IReadOnlyList<StatutEleveApiDto>> ObtenirStatutsElevesAsync(CancellationToken ct) =>
        EchecLecture is { } e ? Task.FromException<IReadOnlyList<StatutEleveApiDto>>(e) : Task.FromResult<IReadOnlyList<StatutEleveApiDto>>(Statuts.ToList());

    public Task<Guid> CreerStatutEleveAsync(CreerStatutEleveApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException<Guid>(e);
        var dto = new StatutEleveApiDto(Guid.NewGuid(), requete.Code, requete.Libelle, Systeme: false, requete.CompteCommeActif);
        Statuts.Add(dto);
        return Task.FromResult(dto.Id);
    }
}

internal sealed class FauxStatutsEnseignants : IStatutEnseignantRepository
{
    public List<StatutEnseignantApiDto> Statuts { get; } = [];

    public Exception? EchecLecture { get; set; }

    public Exception? EchecEcriture { get; set; }

    public Task<IReadOnlyList<StatutEnseignantApiDto>> ObtenirStatutsEnseignantsAsync(CancellationToken ct) =>
        EchecLecture is { } e ? Task.FromException<IReadOnlyList<StatutEnseignantApiDto>>(e) : Task.FromResult<IReadOnlyList<StatutEnseignantApiDto>>(Statuts.ToList());

    public Task<Guid> CreerStatutEnseignantAsync(CreerStatutEnseignantApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException<Guid>(e);
        var dto = new StatutEnseignantApiDto(Guid.NewGuid(), requete.Code, requete.Libelle, Systeme: false);
        Statuts.Add(dto);
        return Task.FromResult(dto.Id);
    }
}

/// <summary>Répond aux questions « qu'est-ce qui dépend de cet élément ? » : aucun dépendant par défaut, ou ce qu'on lui prépare.</summary>
internal sealed class FauxDependants : IServiceDependants
{
    public DependantsArchivage Annee { get; set; } = DependantsArchivage.Aucun;

    public DependantsArchivage Periode { get; set; } = DependantsArchivage.Aucun;

    public DependantsArchivage Niveau { get; set; } = DependantsArchivage.Aucun;

    public DependantsArchivage TypeEvaluation { get; set; } = DependantsArchivage.Aucun;

    public DependantsArchivage Filiere { get; set; } = DependantsArchivage.Aucun;

    public Exception? Echec { get; set; }

    private Task<DependantsArchivage> Repondre(DependantsArchivage valeur) =>
        Echec is { } e ? Task.FromException<DependantsArchivage>(e) : Task.FromResult(valeur);

    public Task<DependantsArchivage> PourAnneeAsync(Guid anneeScolaireId, CancellationToken ct) => Repondre(Annee);

    public Task<DependantsArchivage> PourPeriodeAsync(Guid periodeNotationId, CancellationToken ct) => Repondre(Periode);

    public Task<DependantsArchivage> PourNiveauAsync(Guid niveauClasseId, CancellationToken ct) => Repondre(Niveau);

    public Task<DependantsArchivage> PourTypeEvaluationAsync(Guid typeEvaluationId, CancellationToken ct) => Repondre(TypeEvaluation);

    public Task<DependantsArchivage> PourFiliereAsync(Guid filiereId, CancellationToken ct) => Repondre(Filiere);

    // ---------- Frais de scolarité (RAPPORT.md §100, Phase 1) ----------

    /// <summary>Usage par type de frais ; un type absent n'a aucun usage.</summary>
    public Dictionary<Guid, DependantsFrais> UsagesTypes { get; } = [];

    /// <summary>Usage par période de frais ; une période absente n'a aucun usage.</summary>
    public Dictionary<Guid, DependantsFrais> UsagesPeriodes { get; } = [];

    private Task<T> RepondreFrais<T>(T valeur) => Echec is { } e ? Task.FromException<T>(e) : Task.FromResult(valeur);

    public Task<DependantsFrais> PourTypeFraisAsync(Guid typeFraisId, CancellationToken ct) =>
        RepondreFrais(UsagesTypes.GetValueOrDefault(typeFraisId, DependantsFrais.Aucun));

    public Task<DependantsFrais> PourPeriodeFraisAsync(Guid periodeFraisId, CancellationToken ct) =>
        RepondreFrais(UsagesPeriodes.GetValueOrDefault(periodeFraisId, DependantsFrais.Aucun));

    public Task<IReadOnlyDictionary<Guid, DependantsFrais>> UsagesTypesFraisAsync(CancellationToken ct) =>
        RepondreFrais<IReadOnlyDictionary<Guid, DependantsFrais>>(new Dictionary<Guid, DependantsFrais>(UsagesTypes));

    public Task<IReadOnlyDictionary<Guid, DependantsFrais>> UsagesPeriodesFraisAsync(CancellationToken ct) =>
        RepondreFrais<IReadOnlyDictionary<Guid, DependantsFrais>>(new Dictionary<Guid, DependantsFrais>(UsagesPeriodes));
}
