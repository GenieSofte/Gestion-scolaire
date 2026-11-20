using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class TypeDocument : EntiteBase, IEntiteHybrideEtablissement
{
    public string Nom { get; private set; } = null!;
    public bool Obligatoire { get; private set; }
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    /// <summary>Le certificat de nationalité, pièce fournie d'office à toutes les écoles (RAPPORT.md §159).</summary>
    public static readonly Guid IdCertificatNationalite = Guid.Parse("00000000-0000-0000-0009-000000000001");
    public const string NomCertificatNationalite = "Certificat de nationalité";

    private TypeDocument()
    {
    }

    public TypeDocument(string nom, bool obligatoire, bool systeme, Guid? etablissementId)
    {
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du type de document est obligatoire.");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un type de document système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un type de document personnalisé doit appartenir à un établissement.");
        Garde.Longueur(nom, 100, "Le nom du type de document");

        Id = Guid.NewGuid();
        Nom = nom;
        Obligatoire = obligatoire;
        Systeme = systeme;
        EtablissementId = etablissementId;
        DateCreation = DateTime.UtcNow;
    }

    /// <summary>Renomme la pièce et dit si elle est obligatoire. Une pièce fournie par GénieSchool ne se modifie pas.</summary>
    public void Modifier(string nom, bool obligatoire, DateTime maintenant)
    {
        if (Systeme)
            throw new DomainException($"« {Nom} » est une pièce fournie par GénieSchool et ne peut pas être modifiée.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du type de document est obligatoire.");
        Garde.Longueur(nom, 100, "Le nom du type de document");
        Nom = nom.Trim();
        Obligatoire = obligatoire;
        DateModification = maintenant;
    }
}
