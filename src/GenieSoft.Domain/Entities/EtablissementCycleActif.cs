using GenieSoft.Domain.Common;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Domain.Entities;

public sealed class EtablissementCycleActif : EntiteEtablissement
{
    public Cycle Cycle { get; private set; }
    public DateTime? DateActivation { get; private set; }

    private EtablissementCycleActif()
    {
    }

    public EtablissementCycleActif(Guid etablissementId, Cycle cycle, DateTime? dateActivation = null)
    {
        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
        Cycle = cycle;
        DateActivation = dateActivation;
        DateCreation = DateTime.UtcNow;
    }
}
