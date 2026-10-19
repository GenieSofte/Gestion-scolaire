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

    /// <summary>Point 12.1 de l'audit (2026-10-19, retour en arrière) — annule
    /// <see cref="Exporter"/>, symétrique strict (même garde inversée). Ne
    /// touche jamais aux candidats : AUCUNE donnée de résultat n'existe
    /// encore à ce stade (ResultatExamen reste EnAttente jusqu'à la
    /// convocation), donc rien à préserver explicitement ici.</summary>
    public void AnnulerTransmission(DateTime maintenant)
    {
        if (Etape != EtapeSessionExamen.Transmise)
            throw new DomainException("Seule une liste déjà transmise (et pas encore convoquée) peut voir sa transmission annulée.");

        Etape = EtapeSessionExamen.ListeConstituee;
        MarquerModifie(maintenant);
    }

    /// <summary>Point 12.1 de l'audit (2026-10-19, retour en arrière) — annule
    /// <see cref="MarquerConvoques"/>, symétrique strict. Ne touche jamais aux
    /// candidats : si des résultats ont déjà été saisis pour certains
    /// (CandidatExamen.Resultat), ce retour en arrière les laisse tels quels
    /// — seule l'étape de la session change, jamais une entité CandidatExamen.</summary>
    public void AnnulerConvocation(DateTime maintenant)
    {
        if (Etape != EtapeSessionExamen.Convoques)
            throw new DomainException("Seule une liste déjà convoquée peut voir sa convocation annulée.");

        Etape = EtapeSessionExamen.Transmise;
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
