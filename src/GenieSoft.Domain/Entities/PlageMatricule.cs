using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>Numéros de matricule réservés à un poste (RAPPORT.md §139). Propre au serveur, qui seul les attribue : deux postes hors ligne ne
/// tirent jamais le même numéro. Les plages d'un même compteur (<see cref="Cle"/>) se suivent sans se chevaucher.</summary>
public sealed class PlageMatricule
{
    public Guid Id { get; private set; }
    public Guid EtablissementId { get; private set; }
    public Guid AppareilId { get; private set; }
    public string Cle { get; private set; } = null!;
    public long Debut { get; private set; }
    public long Fin { get; private set; }
    public DateTime AttribueeLe { get; private set; }

    /// <summary>Identifiant de la demande du poste : une même demande, renvoyée après une réponse perdue, reçoit la même plage.</summary>
    public Guid DemandeId { get; private set; }

    private PlageMatricule()
    {
    }

    public PlageMatricule(Guid etablissementId, Guid appareilId, string cle, long debut, long fin, DateTime attribueeLe, Guid demandeId)
    {
        if (demandeId == Guid.Empty)
            throw new DomainException("La demande de plage de matricules est obligatoire.");
        if (string.IsNullOrWhiteSpace(cle))
            throw new DomainException("Le compteur de la plage est obligatoire.");
        if (debut < 1 || fin < debut)
            throw new DomainException("La plage de matricules est invalide.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        AppareilId = appareilId;
        Cle = cle;
        Debut = debut;
        Fin = fin;
        AttribueeLe = attribueeLe;
        DemandeId = demandeId;
    }
}
