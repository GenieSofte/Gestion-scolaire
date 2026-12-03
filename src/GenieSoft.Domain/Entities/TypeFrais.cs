using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class TypeFrais : EntiteBase, IEntiteHybrideEtablissement
{
    public string Nom { get; private set; } = null!;
    public string? Code { get; private set; }
    public bool Obligatoire { get; private set; }
    public bool Recurrent { get; private set; }
    public decimal? MontantDefaut { get; private set; }
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    private TypeFrais()
    {
    }

    public TypeFrais(string nom, string? code, bool obligatoire, bool recurrent, decimal? montantDefaut, bool systeme, Guid? etablissementId)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du type de frais est obligatoire.");
        if (montantDefaut.HasValue && montantDefaut.Value <= 0)
            throw new DomainException("Le montant par défaut doit être strictement positif.");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un type de frais système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un type de frais personnalisé doit appartenir à un établissement.");
        Garde.Longueur(nom, 150, "Le nom du type de frais");
        Garde.Longueur(code, 50, "Le code du type de frais");
        if (montantDefaut.HasValue)
            Garde.Montant(montantDefaut.Value, 12, 2, "Le montant par défaut");

        Id = Guid.NewGuid();
        Nom = nom;
        Code = code;
        Obligatoire = obligatoire;
        Recurrent = recurrent;
        MontantDefaut = montantDefaut;
        Systeme = systeme;
        EtablissementId = etablissementId;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Corrige le nom (RAPPORT.md §100, Phase 1) : une faute de frappe ne force plus à archiver puis recréer le type, ce qui orphelinait ses
    /// tarifs. Seul le NOM change : les tarifs et échéanciers déjà créés pointent vers l'identifiant, ils suivent donc le nouveau nom. Un type fourni
    /// par GénieSchool ne se renomme pas.</summary>
    public void Renommer(string nom, DateTime maintenant)
    {
        if (Systeme)
            throw new DomainException($"« {Nom} » est un type de frais fourni par GénieSchool et ne peut pas être renommé.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du type de frais est obligatoire.");
        Garde.Longueur(nom, 150, "Le nom du type de frais");

        Nom = nom;
        MarquerModifie(maintenant);
    }

    /// <summary>Change le mode de paiement : à chaque période (Scolarité, Cantine) ou une seule fois par an (Inscription, Tenue). Seul l'affichage des
    /// tarifs et les périodes proposées à l'assignation en dépendent : aucun tarif ni échéancier existant n'est modifié. Un type fourni par GénieSchool
    /// est partagé par toutes les écoles : il ne se modifie pas.</summary>
    public void DefinirRecurrence(bool recurrent, DateTime maintenant)
    {
        if (Systeme)
            throw new DomainException($"« {Nom} » est un type de frais fourni par GénieSchool et ne peut pas être modifié.");
        if (Recurrent == recurrent)
            return;

        Recurrent = recurrent;
        MarquerModifie(maintenant);
    }

    /// <summary>Catégorie (Finances, Travail 2c) : un frais obligatoire est facturé d'office à chaque élève de ses niveaux ; un facultatif
    /// s'ajoute élève par élève. Ce qui est déjà facturé ne change pas.</summary>
    public void DefinirObligatoire(bool obligatoire, DateTime maintenant)
    {
        if (Systeme)
            throw new DomainException($"« {Nom} » est un type de frais fourni par GénieSchool et ne peut pas être modifié.");
        if (Obligatoire == obligatoire)
            return;

        Obligatoire = obligatoire;
        MarquerModifie(maintenant);
    }
}
