using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class CategorieDepense : EntiteBase, IEntiteHybrideEtablissement
{
    /// <summary>Catégorie système « Salaires des enseignants » (spec 2026-11-03), posée par migration sur le serveur et sur le poste.</summary>
    public static readonly Guid IdSalairesEnseignants = Guid.Parse("00000000-0000-0000-0006-000000000001");
    public const string NomSalairesEnseignants = "Salaires des enseignants";

    public string Nom { get; private set; } = null!;
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    private CategorieDepense()
    {
    }

    public CategorieDepense(string nom, bool systeme, Guid? etablissementId)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom de la catégorie de dépense est obligatoire.");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Une catégorie de dépense système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Une catégorie de dépense personnalisée doit appartenir à un établissement.");
        Garde.Longueur(nom, 150, "Le nom de la catégorie de dépense");

        Id = Guid.NewGuid();
        Nom = nom;
        Systeme = systeme;
        EtablissementId = etablissementId;
        DateCreation = DateTime.UtcNow;
    }
}
