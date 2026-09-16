using GenieSoft.Domain.Common;

namespace GenieSoft.Domain.Tests.Common;

/// <summary>Double minimal d'EntiteEtablissement pour tester EntiteEtablissementHelper.</summary>
public sealed class EntiteEtablissementDeTest : EntiteEtablissement
{
    public EntiteEtablissementDeTest(Guid etablissementId)
    {
        Id = Guid.NewGuid();
        EtablissementId = etablissementId;
    }
}
