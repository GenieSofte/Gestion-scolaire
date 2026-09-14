using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Entities;

public sealed class EleveTuteur : EntiteEtablissement
{
    public Guid EleveId { get; private set; }
    public Guid TuteurId { get; private set; }
    public bool ContactUrgence { get; private set; }
    public int? OrdrePriorite { get; private set; }

    private EleveTuteur()
    {
    }

    public EleveTuteur(Guid etablissementId, Guid eleveId, Guid tuteurId, bool contactUrgence = false, int? ordrePriorite = null)
    {
        if (eleveId == Guid.Empty)
            throw new DomainException("L'élève est obligatoire.");
        if (tuteurId == Guid.Empty)
            throw new DomainException("Le tuteur est obligatoire.");

        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        EleveId = eleveId;
        TuteurId = tuteurId;
        ContactUrgence = contactUrgence;
        OrdrePriorite = ordrePriorite;
        DateCreation = DateTime.UtcNow;
    }
}
