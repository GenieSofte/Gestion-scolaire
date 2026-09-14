using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class EtablissementCycleActifTests
{
    [Fact]
    public void Constructeur_cree_une_activation_valide()
    {
        var etablissementId = Guid.NewGuid();
        var maintenant = new DateTime(2026, 9, 5, 0, 0, 0, DateTimeKind.Utc);

        var activation = new EtablissementCycleActif(etablissementId, Cycle.College, maintenant);

        Assert.NotEqual(Guid.Empty, activation.Id);
        Assert.Equal(etablissementId, activation.EtablissementId);
        Assert.Equal(Cycle.College, activation.Cycle);
        Assert.Equal(maintenant, activation.DateActivation);
    }

    [Fact]
    public void Constructeur_accepte_une_date_activation_absente()
    {
        var activation = new EtablissementCycleActif(Guid.NewGuid(), Cycle.Primaire);

        Assert.Null(activation.DateActivation);
    }
}
