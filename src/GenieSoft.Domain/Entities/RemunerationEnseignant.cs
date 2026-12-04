using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>Salaire prévu d'un enseignant : salaire du mois, ou prix d'une heure. Table à part de la fiche (spec 2026-11-03) : elle ne descend
/// que sur les postes qui consultent les dépenses. Son identifiant est celui de l'enseignant : un seul salaire prévu par enseignant, même
/// quand deux postes hors ligne le définissent chacun de leur côté.</summary>
public sealed class RemunerationEnseignant : EntiteEtablissement
{
    public Guid EnseignantId { get; private set; }
    public ModeRemuneration Mode { get; private set; }
    public decimal Montant { get; private set; }

    /// <summary>Travail 12c : année du tarif ; null = tarif valable pour toutes les années (tarifs saisis avant le rattachement).</summary>
    public Guid? AnneeScolaireId { get; private set; }

    public void RattacherAnnee(Guid? anneeScolaireId) => AnneeScolaireId = anneeScolaireId;

    private RemunerationEnseignant()
    {
    }

    public RemunerationEnseignant(Guid etablissementId, Guid enseignantId, ModeRemuneration mode, decimal montant)
    {
        if (enseignantId == Guid.Empty)
            throw new DomainException("L'enseignant du salaire prévu est obligatoire.");
        Verifier(enseignantId, enseignantId, mode, montant);

        Id = enseignantId;
        EtablissementId = etablissementId;
        EnseignantId = enseignantId;
        Mode = mode;
        Montant = montant;
        DateCreation = DateTime.UtcNow;
    }

    public void Modifier(ModeRemuneration mode, decimal montant, DateTime maintenant)
    {
        Verifier(Id, EnseignantId, mode, montant);
        Mode = mode;
        Montant = montant;
        MarquerModifie(maintenant);
    }

    /// <summary>Règles rejouées par le serveur au push : la fusion par réflexion contourne le constructeur.</summary>
    public static void Verifier(Guid id, Guid enseignantId, ModeRemuneration mode, decimal montant)
    {
        if (id != enseignantId)
            throw new DomainException("Le salaire prévu doit porter l'identifiant de son enseignant.");
        if (!Enum.IsDefined(mode))
            throw new DomainException("Le mode de rémunération est inconnu.");
        if (montant <= 0)
            throw new DomainException("Le salaire prévu doit être strictement positif.");
        if (decimal.Round(montant, 2) != montant)
            throw new DomainException("Le salaire prévu ne peut pas avoir plus de deux décimales.");
        Garde.Montant(montant, 12, 2, "Le salaire prévu");
    }
}
