using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>
/// Une ligne d'audit append-only pour une <see cref="Presence"/> : capture l'état
/// avant/après à chaque création, modification de statut ou justification — jamais
/// mise à jour ni réutilisée, une nouvelle ligne par action. Seule façon de "garder
/// les historiques" demandée pour le registre des absences : Presence.Modifier()/
/// Justifier() écrasent l'état précédent sans cela (voir RAPPORT.md §58).
/// </summary>
public sealed class HistoriquePresence : EntiteEtablissement
{
    public Guid PresenceId { get; private set; }
    public TypeActionHistoriquePresence TypeAction { get; private set; }
    public StatutPresence? AncienStatut { get; private set; }
    public StatutPresence? NouveauStatut { get; private set; }
    public Guid? AncienMotifAbsenceId { get; private set; }
    public Guid? NouveauMotifAbsenceId { get; private set; }
    public StatutJustification? AncienneJustification { get; private set; }
    public StatutJustification? NouvelleJustification { get; private set; }

    /// <summary>Qui a effectué l'action — nullable (amorçage, imports) comme
    /// Presence.EnregistrePar.</summary>
    public Guid? ModifiePar { get; private set; }

    public DateTime DateAction { get; private set; }

    private HistoriquePresence()
    {
    }

    public HistoriquePresence(
        Guid etablissementId,
        Guid presenceId,
        TypeActionHistoriquePresence typeAction,
        StatutPresence? ancienStatut,
        StatutPresence? nouveauStatut,
        Guid? ancienMotifAbsenceId,
        Guid? nouveauMotifAbsenceId,
        StatutJustification? ancienneJustification,
        StatutJustification? nouvelleJustification,
        Guid? modifiePar,
        DateTime dateAction)
    {
        if (presenceId == Guid.Empty)
            throw new DomainException("La présence est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        PresenceId = presenceId;
        TypeAction = typeAction;
        AncienStatut = ancienStatut;
        NouveauStatut = nouveauStatut;
        AncienMotifAbsenceId = ancienMotifAbsenceId;
        NouveauMotifAbsenceId = nouveauMotifAbsenceId;
        AncienneJustification = ancienneJustification;
        NouvelleJustification = nouvelleJustification;
        ModifiePar = modifiePar;
        DateAction = DateTime.SpecifyKind(dateAction, DateTimeKind.Utc);
        DateCreation = DateAction;
    }
}
