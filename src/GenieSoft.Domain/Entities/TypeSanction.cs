using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class TypeSanction : EntiteBase, IEntiteHybrideEtablissement
{
    public string Code { get; private set; } = null!;
    public string Libelle { get; private set; } = null!;
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    private TypeSanction()
    {
    }

    public TypeSanction(string code, string libelle, bool systeme, Guid? etablissementId)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Le code du type de sanction est obligatoire.");
        if (string.IsNullOrWhiteSpace(libelle))
            throw new DomainException("Le libellé du type de sanction est obligatoire.");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un type de sanction système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un type de sanction personnalisé doit appartenir à un établissement.");
        Garde.Longueur(code, 50, "Le code du type de sanction");
        Garde.Longueur(libelle, 150, "Le libellé du type de sanction");

        Id = Guid.NewGuid();
        Code = code;
        Libelle = libelle;
        Systeme = systeme;
        EtablissementId = etablissementId;
        DateCreation = DateTime.UtcNow;
    }
}
