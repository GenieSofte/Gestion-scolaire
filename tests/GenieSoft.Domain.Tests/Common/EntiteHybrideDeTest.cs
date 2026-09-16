using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Tests.Common;

/// <summary>Double minimal d'une entité "système/établissement" pour tester EntiteEtablissementHelper.</summary>
public sealed class EntiteHybrideDeTest : EntiteBase, IEntiteHybrideEtablissement
{
    public Guid? EtablissementId { get; }

    public EntiteHybrideDeTest(Guid? etablissementId)
    {
        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
    }
}
