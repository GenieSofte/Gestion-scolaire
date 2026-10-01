using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class StatutEleve : EntiteBase, IEntiteHybrideEtablissement
{
    public string Code { get; private set; } = null!;
    public string Libelle { get; private set; } = null!;
    public bool Systeme { get; private set; }
    public Guid? EtablissementId { get; private set; }

    /// <summary>Si vrai (par défaut), un élève portant ce statut compte
    /// comme actif (Eleve.Actif, via Eleve.ChangerStatut) — faux pour les
    /// statuts de sortie ("Transféré", "Diplômé", "Abandonné", "Inactif"...).
    /// Remplace le codage en dur des seuls codes "ACTIF"/"INACTIF" qui
    /// existait avant (RAPPORT.md §39) : n'importe quel statut personnalisé
    /// peut désormais désactiver correctement un élève, pas seulement
    /// "INACTIF" au sens strict.</summary>
    public bool CompteCommeActif { get; private set; }

    private StatutEleve()
    {
    }

    public StatutEleve(string code, string libelle, bool systeme, Guid? etablissementId, bool compteCommeActif = true)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new DomainException("Le code du statut élève est obligatoire.");
        if (string.IsNullOrWhiteSpace(libelle))
            throw new DomainException("Le libellé du statut élève est obligatoire.");
        if (systeme && etablissementId.HasValue)
            throw new DomainException("Un statut élève système ne peut pas appartenir à un établissement.");
        if (!systeme && !etablissementId.HasValue)
            throw new DomainException("Un statut élève personnalisé doit appartenir à un établissement.");
        Garde.Longueur(code, 50, "Le code du statut élève");
        Garde.Longueur(libelle, 100, "Le libellé du statut élève");

        Id = Guid.NewGuid();
        Code = code;
        Libelle = libelle;
        Systeme = systeme;
        EtablissementId = etablissementId;
        CompteCommeActif = compteCommeActif;
        DateCreation = DateTime.UtcNow;
    }
}
