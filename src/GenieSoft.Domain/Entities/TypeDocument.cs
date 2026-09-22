using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class TypeDocument : EntiteBase, IEntiteHybrideEtablissement
{
    public string Nom { get; private set; } = null!;
    public bool Obligatoire { get; private set; }
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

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
}
