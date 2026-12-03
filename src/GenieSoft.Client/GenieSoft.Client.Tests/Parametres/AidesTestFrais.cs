using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Parametres;

namespace GenieSoft.Client.Tests.Parametres;

/// <summary>Faux dépôts de Paramètres &gt; Frais de scolarité (RAPPORT.md §100, Phase 1) : ils mémorisent ce qu'on leur demande, sans base de données.</summary>
internal sealed class FauxTypesFrais : ITypeFraisRepository
{
    public List<TypeFraisApiDto> Types { get; } = [];

    public Exception? EchecLecture { get; set; }

    public Exception? EchecEcriture { get; set; }

    public int NombreLectures { get; private set; }

    public List<CreerTypeFraisApiRequest> Creations { get; } = [];

    public List<(Guid Id, string Nom)> Renommages { get; } = [];

    public List<Guid> Archives { get; } = [];

    public List<Guid> Restaurations { get; } = [];

    public List<(Guid Id, bool Recurrent)> Recurrences { get; } = [];

    public TypeFraisApiDto Ajouter(string nom, bool systeme = false, bool archive = false, bool recurrent = true, bool obligatoire = true)
    {
        var dto = new TypeFraisApiDto(Guid.NewGuid(), nom, null, obligatoire, recurrent, null, systeme, systeme ? null : Guid.NewGuid(), archive);
        Types.Add(dto);
        return dto;
    }

    public Task<IReadOnlyList<TypeFraisApiDto>> ObtenirTypesFraisAsync(CancellationToken ct)
    {
        NombreLectures++;
        return EchecLecture is { } e ? Task.FromException<IReadOnlyList<TypeFraisApiDto>>(e) : Task.FromResult<IReadOnlyList<TypeFraisApiDto>>(Types.ToList());
    }

    public Task<Guid> CreerTypeFraisAsync(CreerTypeFraisApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException<Guid>(e);
        Creations.Add(requete);
        return Task.FromResult(Ajouter(requete.Nom, recurrent: requete.Recurrent, obligatoire: requete.Obligatoire).Id);
    }

    public Task ArchiverTypeFraisAsync(Guid id, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Archives.Add(id);
        Types[Types.FindIndex(t => t.Id == id)] = Types.Single(t => t.Id == id) with { EstArchive = true };
        return Task.CompletedTask;
    }

    public Task RenommerTypeFraisAsync(Guid id, string nom, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Renommages.Add((id, nom));
        Types[Types.FindIndex(t => t.Id == id)] = Types.Single(t => t.Id == id) with { Nom = nom };
        return Task.CompletedTask;
    }

    public Task RestaurerTypeFraisAsync(Guid id, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Restaurations.Add(id);
        Types[Types.FindIndex(t => t.Id == id)] = Types.Single(t => t.Id == id) with { EstArchive = false };
        return Task.CompletedTask;
    }

    public List<(Guid Id, bool Obligatoire)> Categories { get; } = [];

    public int FacturesParCategorie { get; set; }

    public Task<int> DefinirObligatoireTypeFraisAsync(Guid id, bool obligatoire, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException<int>(e);
        Categories.Add((id, obligatoire));
        var i = Types.FindIndex(t => t.Id == id);
        Types[i] = Types[i] with { Obligatoire = obligatoire };
        return Task.FromResult(obligatoire ? FacturesParCategorie : 0);
    }

    public Task DefinirRecurrenceTypeFraisAsync(Guid id, bool recurrent, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Recurrences.Add((id, recurrent));
        Types[Types.FindIndex(t => t.Id == id)] = Types.Single(t => t.Id == id) with { Recurrent = recurrent };
        return Task.CompletedTask;
    }
}

internal sealed class FauxPeriodesFrais : IPeriodeFraisRepository
{
    public List<PeriodeFraisApiDto> Periodes { get; } = [];

    public Exception? EchecLecture { get; set; }

    public Exception? EchecEcriture { get; set; }

    public int NombreLectures { get; private set; }

    public List<CreerPeriodeFraisApiRequest> Creations { get; } = [];

    public List<(Guid Id, string Libelle)> Renommages { get; } = [];

    public List<Guid> Archives { get; } = [];

    public List<Guid> Restaurations { get; } = [];

    public PeriodeFraisApiDto Ajouter(string libelle, bool systeme = false, bool archive = false)
    {
        var dto = new PeriodeFraisApiDto(Guid.NewGuid(), libelle.ToUpperInvariant().Replace(' ', '_'), libelle, systeme, systeme ? null : Guid.NewGuid(), archive);
        Periodes.Add(dto);
        return dto;
    }

    public Task<IReadOnlyList<PeriodeFraisApiDto>> ObtenirPeriodesFraisAsync(CancellationToken ct)
    {
        NombreLectures++;
        return EchecLecture is { } e ? Task.FromException<IReadOnlyList<PeriodeFraisApiDto>>(e) : Task.FromResult<IReadOnlyList<PeriodeFraisApiDto>>(Periodes.ToList());
    }

    public Task<Guid> CreerPeriodeFraisAsync(CreerPeriodeFraisApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException<Guid>(e);
        Creations.Add(requete);
        return Task.FromResult(Ajouter(requete.Libelle).Id);
    }

    public Task ArchiverPeriodeFraisAsync(Guid id, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Archives.Add(id);
        Periodes[Periodes.FindIndex(p => p.Id == id)] = Periodes.Single(p => p.Id == id) with { EstArchive = true };
        return Task.CompletedTask;
    }

    public Task RenommerPeriodeFraisAsync(Guid id, string libelle, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Renommages.Add((id, libelle));
        Periodes[Periodes.FindIndex(p => p.Id == id)] = Periodes.Single(p => p.Id == id) with { Libelle = libelle };
        return Task.CompletedTask;
    }

    public Task RestaurerPeriodeFraisAsync(Guid id, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Restaurations.Add(id);
        Periodes[Periodes.FindIndex(p => p.Id == id)] = Periodes.Single(p => p.Id == id) with { EstArchive = false };
        return Task.CompletedTask;
    }
}

/// <summary>Jeu de données et fabrique des ViewModels de Frais pour les tests : 2 types (Scolarité, Inscription), 2 périodes (Annuel, Trimestre 1) et 4 niveaux
/// (CP, 5ème, 6ème, Seconde), dans un établissement privé qui n'a activé aucun type d'enseignement.</summary>
internal sealed class CadreFrais
{
    public FauxTypesFrais Types { get; } = new();

    public FauxPeriodesFrais Periodes { get; } = new();

    public FauxNiveaux Niveaux { get; } = new();

    public FauxGrilles Grilles { get; }

    public FauxEtablissement Etablissement { get; } = new();

    public FauxTypesEnseignement TypesEnseignement { get; } = new();

    public FauxDependants Dependants { get; } = new();

    public FauxModaleScriptee Modale { get; } = new();

    public TypeFraisApiDto Scolarite { get; private set; } = null!;

    public TypeFraisApiDto Inscription { get; private set; } = null!;

    public PeriodeFraisApiDto Annuel { get; private set; } = null!;

    public PeriodeFraisApiDto Trimestre1 { get; private set; } = null!;

    public NiveauClasseApiDto Cp { get; private set; } = null!;

    public NiveauClasseApiDto Cinquieme { get; private set; } = null!;

    public NiveauClasseApiDto Sixieme { get; private set; } = null!;

    public NiveauClasseApiDto Seconde { get; private set; } = null!;

    public CadreFrais() => Grilles = new FauxGrilles(Types, Periodes, Niveaux);

    public static CadreFrais AvecDonnees()
    {
        var cadre = new CadreFrais();
        cadre.Scolarite = cadre.Types.Ajouter("Scolarité");
        cadre.Inscription = cadre.Types.Ajouter("Inscription");
        cadre.Annuel = cadre.Periodes.Ajouter("Annuel");
        cadre.Trimestre1 = cadre.Periodes.Ajouter("Trimestre 1");
        cadre.Cp = cadre.AjouterNiveau("CP", CycleApi.Primaire);
        cadre.Cinquieme = cadre.AjouterNiveau("5ème", CycleApi.College);
        cadre.Sixieme = cadre.AjouterNiveau("6ème", CycleApi.College);
        cadre.Seconde = cadre.AjouterNiveau("Seconde", CycleApi.Lycee);
        return cadre;
    }

    public NiveauClasseApiDto AjouterNiveau(string nom, CycleApi cycle)
    {
        var niveau = new NiveauClasseApiDto(Guid.NewGuid(), nom, cycle);
        Niveaux.Niveaux.Add(niveau);
        return niveau;
    }

    public void DefinirSecteur(SecteurApi secteur) => Etablissement.Etablissement = Etablissement.Etablissement with { Secteur = secteur };

    public TarifsViewModel CreerTarifs() => new(Types, Periodes, Grilles, Niveaux, Etablissement, TypesEnseignement, Modale);

    public TypesFraisViewModel CreerTypes() => new(Types, Dependants, Modale);

    public PeriodesFraisViewModel CreerPeriodes() => new(Periodes, Dependants, Modale);

    public ParametresFraisViewModel CreerConteneur() =>
        new(Types, Periodes, Grilles, Niveaux, Etablissement, TypesEnseignement, Dependants, Modale);
}

/// <summary>Faux dépôt de tarifs. Il ne rejoue PAS les règles du service local (elles sont éprouvées dans <c>ServicesFraisTests</c>) : il enregistre les demandes
/// reçues, résout les noms comme le fait le service, et peut échouer à la demande.</summary>
internal sealed class FauxGrilles : IGrilleTarifaireRepository
{
    private readonly FauxTypesFrais _types;
    private readonly FauxPeriodesFrais _periodes;
    private readonly FauxNiveaux _niveaux;

    public FauxGrilles(FauxTypesFrais types, FauxPeriodesFrais periodes, FauxNiveaux niveaux)
    {
        _types = types;
        _periodes = periodes;
        _niveaux = niveaux;
    }

    public List<GrilleTarifaireApiDto> Grilles { get; } = [];

    public List<CreerGrilleTarifaireApiRequest> Creations { get; } = [];

    public List<(Guid Id, decimal Montant)> Modifications { get; } = [];

    public List<Guid> Archivees { get; } = [];

    public Exception? EchecLecture { get; set; }

    public Exception? EchecEcriture { get; set; }

    /// <summary>Si renseigné, une création échoue dès que ce nombre de créations a déjà réussi.</summary>
    public int? EchecAPartirDe { get; set; }

    public GrilleTarifaireApiDto Ajouter(
        TypeFraisApiDto type, PeriodeFraisApiDto periode, NiveauClasseApiDto? niveau, decimal montant,
        SecteurApi secteur = SecteurApi.Prive, TypeEnseignementApi typeEnseignement = TypeEnseignementApi.General)
    {
        var dto = new GrilleTarifaireApiDto(Guid.NewGuid(), type.Id, type.Nom, periode.Id, periode.Libelle, secteur, typeEnseignement, montant, niveau?.Id, niveau?.Nom);
        Grilles.Add(dto);
        return dto;
    }

    public Task<IReadOnlyList<GrilleTarifaireApiDto>> ObtenirGrillesTarifairesAsync(CancellationToken ct) =>
        EchecLecture is { } e ? Task.FromException<IReadOnlyList<GrilleTarifaireApiDto>>(e) : Task.FromResult<IReadOnlyList<GrilleTarifaireApiDto>>(Grilles.ToList());

    public Task<Guid> CreerGrilleTarifaireAsync(CreerGrilleTarifaireApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException<Guid>(e);
        if (EchecAPartirDe is { } n && Creations.Count >= n)
            return Task.FromException<Guid>(new GenieSoft.Domain.Exceptions.DomainException("Vous n'avez pas le droit d'ajouter un tarif. Demandez à un administrateur de le faire."));

        Creations.Add(requete);
        var type = _types.Types.Single(t => t.Id == requete.TypeFraisId);
        var periode = _periodes.Periodes.Single(p => p.Id == requete.PeriodeFraisId);
        var niveau = _niveaux.Niveaux.SingleOrDefault(x => x.Id == requete.NiveauClasseId);
        return Task.FromResult(Ajouter(type, periode, niveau, requete.Montant, requete.Secteur, requete.TypeEnseignement).Id);
    }

    public Task ModifierGrilleTarifaireAsync(Guid grilleTarifaireId, ModifierGrilleTarifaireApiRequest requete, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Modifications.Add((grilleTarifaireId, requete.Montant));
        Grilles[Grilles.FindIndex(g => g.Id == grilleTarifaireId)] = Grilles.Single(g => g.Id == grilleTarifaireId) with { Montant = requete.Montant };
        return Task.CompletedTask;
    }

    public Task ArchiverGrilleTarifaireAsync(Guid grilleTarifaireId, CancellationToken ct)
    {
        if (EchecEcriture is { } e) return Task.FromException(e);
        Archivees.Add(grilleTarifaireId);
        Grilles.RemoveAll(g => g.Id == grilleTarifaireId);
        return Task.CompletedTask;
    }

    public Task<decimal?> ResoudreMontantSuggereAsync(Guid typeFraisId, Guid periodeFraisId, Guid classeId, CancellationToken ct) => Task.FromResult<decimal?>(null);
}
