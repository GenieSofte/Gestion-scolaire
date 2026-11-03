using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class DepenseSalaireTests
{
    private static readonly Guid Salaires = CategorieDepense.IdSalairesEnseignants;
    private static readonly DateTime Novembre = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    private static Depense Creer(Guid categorie, Guid? enseignantId, DateTime? mois, decimal? heures = null) =>
        new(Guid.NewGuid(), categorie, Guid.NewGuid(), 50_000m, DateTime.UtcNow, "Amadou Ibrahim", null, null, null, Guid.NewGuid(),
            enseignantId, mois, heures);

    [Fact]
    public void Un_salaire_garde_l_enseignant_le_mois_et_les_heures()
    {
        var enseignantId = Guid.NewGuid();

        var depense = Creer(Salaires, enseignantId, Novembre, 12.5m);

        Assert.Equal(enseignantId, depense.EnseignantId);
        Assert.Equal(Novembre, depense.MoisPaye);
        Assert.Equal(12.5m, depense.NombreHeures);
    }

    [Fact]
    public void La_categorie_des_salaires_exige_un_enseignant() =>
        Assert.Throws<DomainException>(() => Creer(Salaires, null, Novembre));

    [Fact]
    public void Un_enseignant_exige_la_categorie_des_salaires() =>
        Assert.Throws<DomainException>(() => Creer(Guid.NewGuid(), Guid.NewGuid(), Novembre));

    [Fact]
    public void Un_salaire_exige_le_mois_paye() =>
        Assert.Throws<DomainException>(() => Creer(Salaires, Guid.NewGuid(), null));

    [Fact]
    public void Le_mois_paye_est_le_premier_jour_du_mois() =>
        Assert.Throws<DomainException>(() => Creer(Salaires, Guid.NewGuid(), new DateTime(2026, 11, 15, 0, 0, 0, DateTimeKind.Utc)));

    [Theory]
    [InlineData(-1)]
    [InlineData(400.01)]
    public void Les_heures_sont_bornees(decimal heures) =>
        Assert.Throws<DomainException>(() => Creer(Salaires, Guid.NewGuid(), Novembre, heures));

    [Fact]
    public void Des_heures_sans_enseignant_sont_refusees() =>
        Assert.Throws<DomainException>(() => Creer(Guid.NewGuid(), null, null, 3m));

    [Fact]
    public void Une_depense_ordinaire_reste_valide()
    {
        var depense = Creer(Guid.NewGuid(), null, null);

        Assert.Null(depense.EnseignantId);
        Assert.Null(depense.MoisPaye);
    }
}
