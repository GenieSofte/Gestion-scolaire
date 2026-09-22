using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class Role : EntiteBase
{
    public string Code { get; private set; } = null!;
    public string Nom { get; private set; } = null!;
    public string? Description { get; private set; }
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    private Role()
    {
    }

    public Role(string code, string nom, bool systeme, Guid? etablissementId, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Le code du rôle est obligatoire.");
        if (string.IsNullOrWhiteSpace(nom))
            throw new DomainException("Le nom du rôle est obligatoire.");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un rôle système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un rôle personnalisé doit appartenir à un établissement.");
        Garde.Longueur(code, 50, "Le code du rôle");
        Garde.Longueur(nom, 100, "Le nom du rôle");

        Id = Guid.NewGuid();
        Code = code;
        Nom = nom;
        Description = description;
        Systeme = systeme;
        EtablissementId = etablissementId;
        DateCreation = DateTime.UtcNow;
    }
}
