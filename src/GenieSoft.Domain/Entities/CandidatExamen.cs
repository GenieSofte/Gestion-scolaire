using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

/// <summary>Un élève inscrit comme candidat à une SessionExamen — la classe
/// est capturée à l'inclusion (pas recalculée depuis l'inscription courante
/// de l'élève), pour que la liste reste stable même si l'élève change de
/// classe après coup.</summary>
public sealed class CandidatExamen : EntiteEtablissement
{
    public Guid SessionExamenId { get; private set; }
    public Guid EleveId { get; private set; }
    public Guid ClasseId { get; private set; }
    public ResultatExamen Resultat { get; private set; }

    private CandidatExamen()
    {
    }

    public CandidatExamen(Guid etablissementId, Guid sessionExamenId, Guid eleveId, Guid classeId)
    {
        if (sessionExamenId == Guid.Empty)
            throw new DomainException("La session d'examen est obligatoire.");
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (classeId == Guid.Empty)
            throw new DomainException("La classe est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        SessionExamenId = sessionExamenId;
        EleveId = eleveId;
        ClasseId = classeId;
        Resultat = ResultatExamen.EnAttente;
        DateCreation = DateTime.UtcNow;
    }

    public void DefinirResultat(ResultatExamen resultat, DateTime maintenant)
    {
        Resultat = resultat;
        MarquerModifie(maintenant);
    }
}
