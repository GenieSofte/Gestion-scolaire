using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class TypeFiliere : EntiteBase, IEntiteHybrideEtablissement
{
    public string Code { get; private set; } = null!;
    public string Nom { get; private set; } = null!;
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    private TypeFiliere()
    {
    }

    public TypeFiliere(string code, string nom, bool systeme, Guid? etablissementId)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Le code du type de filière est obligatoire.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du type de filière est obligatoire.");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un type de filière système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un type de filière personnalisé doit appartenir à un établissement.");
        Garde.Longueur(code, 50, "Le code du type de filière");
        Garde.Longueur(nom, 100, "Le nom du type de filière");

        Id = Guid.NewGuid();
        Code = code;
        Nom = nom;
        Systeme = systeme;
        EtablissementId = etablissementId;
        DateCreation = DateTime.UtcNow;
    }
}
