using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class HistoriqueScolaire : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public string AnneeScolaire { get; private set; } = null!;
    public string NomEtablissement { get; private set; } = null!;
    public string NiveauClasse { get; private set; } = null!;
    public decimal? MoyenneGenerale { get; private set; }
    public int? Rang { get; private set; }
    public string? Decision { get; private set; }

    private HistoriqueScolaire()
    {
    }

    public HistoriqueScolaire(
        Guid etablissementId,
        Guid eleveId,
        string anneeScolaire,
        string nomEtablissement,
        string niveauClasse,
        decimal? moyenneGenerale = null,
        int? rang = null,
        string? decision = null)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (string.IsNullOrWhiteSpace(anneeScolaire))
            throw new DomainException("L'année scolaire est obligatoire.");
        if (string.IsNullOrWhiteSpace(nomEtablissement))
            throw new DomainException("Le nom de l'établissement est obligatoire.");
        if (string.IsNullOrWhiteSpace(niveauClasse))
            throw new DomainException("Le niveau de classe est obligatoire.");
        Garde.Longueur(anneeScolaire, 20, "L'année scolaire");
        Garde.Longueur(nomEtablissement, 200, "Le nom de l'établissement");
        Garde.Longueur(niveauClasse, 50, "Le niveau de classe");
        if (moyenneGenerale.HasValue)
            Garde.Montant(moyenneGenerale.Value, 5, 2, "La moyenne générale");
        Garde.Longueur(decision, 200, "La décision");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        AnneeScolaire = anneeScolaire;
        NomEtablissement = nomEtablissement;
        NiveauClasse = niveauClasse;
        MoyenneGenerale = moyenneGenerale;
        Rang = rang;
        Decision = decision;
        DateCreation = DateTime.UtcNow;
    }
}
