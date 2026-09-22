using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>
/// Une session d'examen national (BEPC ou Baccalauréat) pour une année
/// scolaire donnée. Les candidats (<see cref="CandidatExamen"/>) sont une
/// entité séparée liée par SessionExamenId — même patron que Bulletin/
/// LigneBulletin, pas une collection EF possédée.
///
/// Le cycle de vie suit exactement le stepper de la maquette (examens.html) :
/// ListeConstituee (état initial, à la création) → Transmise (Exporter) →
/// Convoques (MarquerConvoques) → ResultatsRecus (dès que tous les candidats
/// ont un résultat, voir EnregistrerResultatCandidatHandler). Chaque
/// transition refuse d'être appelée hors ordre.
/// </summary>
public sealed class SessionExamen : EntiteEtablissement
{
    public TypeExamen Type { get; private set; }
    public Guid AnneeScolaireId { get; private set; }
    public EtapeSessionExamen Etape { get; private set; }

    private SessionExamen()
    {
    }

    public SessionExamen(Guid etablissementId, TypeExamen type, Guid anneeScolaireId)
    {
        if (anneeScolaireId == Guid.Empty)
            throw new DomainException("L'année scolaire est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        Type = type;
        AnneeScolaireId = anneeScolaireId;
        Etape = EtapeSessionExamen.ListeConstituee;
        DateCreation = DateTime.UtcNow;
    }

    public void Exporter(DateTime maintenant)
    {
        if (Etape != EtapeSessionExamen.ListeConstituee)
            throw new DomainException("La liste des candidats a déjà été transmise.");

        Etape = EtapeSessionExamen.Transmise;
        MarquerModifie(maintenant);
    }

    public void MarquerConvoques(DateTime maintenant)
    {
        if (Etape != EtapeSessionExamen.Transmise)
            throw new DomainException("La liste des candidats doit d'abord être transmise.");

        Etape = EtapeSessionExamen.Convoques;
        MarquerModifie(maintenant);
    }

    /// <summary>Positionnée par EnregistrerResultatCandidatHandler, jamais
    /// directement par un contrôleur : dépend de l'état de TOUS les candidats
    /// de la session (une autre entité), pas seulement de SessionExamen.</summary>
    public void MarquerResultatsRecus(DateTime maintenant)
    {
        if (Etape != EtapeSessionExamen.Convoques)
            throw new DomainException("Les candidats doivent d'abord être convoqués.");

        Etape = EtapeSessionExamen.ResultatsRecus;
        MarquerModifie(maintenant);
    }
}
