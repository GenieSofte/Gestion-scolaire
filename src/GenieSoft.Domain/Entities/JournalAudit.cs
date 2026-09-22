using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class JournalAudit : EntiteEtablissement
{
    public Guid UtilisateurId { get; private set; }
    public string Action { get; private set; } = null!;
    public string? Module { get; private set; }
    public string? TypeEntite { get; private set; }
    public Guid? EntiteId { get; private set; }
    public string? AnciennesValeurs { get; private set; }
    public string? NouvellesValeurs { get; private set; }
    public DateTime Horodatage { get; private set; }

    private JournalAudit()
    {
    }

    public JournalAudit(
        Guid etablissementId,
        Guid utilisateurId,
        string action,
        DateTime horodatage,
        string? module = null,
        string? typeEntite = null,
        Guid? entiteId = null,
        string? anciennesValeurs = null,
        string? nouvellesValeurs = null)
    {
        if (utilisateurId == Guid.Empty)
            throw new DomainException("L'utilisateur est obligatoire pour une entrée d'audit.");
        if (string.IsNullOrWhiteSpace(action))
            throw new DomainException("L'action est obligatoire pour une entrée d'audit.");
        Garde.Longueur(action, 100, "L'action");
        Garde.Longueur(module, 50, "Le module");
        Garde.Longueur(typeEntite, 50, "Le type d'entité");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        UtilisateurId = utilisateurId;
        Action = action;
        Module = module;
        TypeEntite = typeEntite;
        EntiteId = entiteId;
        AnciennesValeurs = anciennesValeurs;
        NouvellesValeurs = nouvellesValeurs;
        Horodatage = horodatage;
        DateCreation = horodatage;
    }
}
