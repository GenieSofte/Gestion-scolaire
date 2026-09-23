using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class StatutEnseignant : EntiteBase, IEntiteHybrideEtablissement
{
    public string Code { get; private set; } = null!;
    public string Libelle { get; private set; } = null!;
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    private StatutEnseignant()
    {
    }

    public StatutEnseignant(string code, string libelle, bool systeme, Guid? etablissementId)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Le code du statut enseignant est obligatoire.");
        if (string.IsNullOrWhiteSpace(libelle))
            throw new DomainException("Le libellé du statut enseignant est obligatoire.");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un statut enseignant système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un statut enseignant personnalisé doit appartenir à un établissement.");
        Garde.Longueur(code, 50, "Le code du statut enseignant");
        Garde.Longueur(libelle, 100, "Le libellé du statut enseignant");

        Id = Guid.NewGuid();
        Code = code;
        Libelle = libelle;
        Systeme = systeme;
        EtablissementId = etablissementId;
        DateCreation = DateTime.UtcNow;
    }
}
