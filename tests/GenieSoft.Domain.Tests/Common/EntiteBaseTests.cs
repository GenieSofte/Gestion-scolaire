using GenieSoft.Domain.Common;
using Xunit;

namespace GenieSoft.Domain.Tests.Common;

file sealed class EntiteDeTest : EntiteBase
{
    public EntiteDeTest() => Id = Guid.NewGuid();
    public void Modifier(DateTime maintenant) => MarquerModifie(maintenant);
}

public class EntiteBaseTests
{
    [Fact]
    public void MarquerModifie_renseigne_la_date_de_modification()
    {
        var entite = new EntiteDeTest();
        var maintenant = new DateTime(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

        entite.Modifier(maintenant);

        Assert.Equal(maintenant, entite.DateModification);
    }

    [Fact]
    public void DateModification_est_nulle_par_defaut()
    {
        var entite = new EntiteDeTest();

        Assert.Null(entite.DateModification);
    }
}
