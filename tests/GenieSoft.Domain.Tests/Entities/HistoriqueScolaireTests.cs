using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class HistoriqueScolaireTests
{
    [Fact]
    public void Constructeur_cree_un_historique_avec_les_valeurs_fournies()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();

        var historique = new HistoriqueScolaire(
            etablissementId, eleveId, "2024-2025", "École Primaire de Niamey", "CM2",
            moyenneGenerale: 14.5m, rang: 3, decision: "Admis en 6ème");

        Assert.Equal(etablissementId, historique.EtablissementId);
        Assert.Equal(eleveId, historique.EleveId);
        Assert.Equal("2024-2025", historique.AnneeScolaire);
        Assert.Equal("École Primaire de Niamey", historique.NomEtablissement);
        Assert.Equal("CM2", historique.NiveauClasse);
        Assert.Equal(14.5m, historique.MoyenneGenerale);
        Assert.Equal(3, historique.Rang);
        Assert.Equal("Admis en 6ème", historique.Decision);
    }

    [Fact]
    public void Constructeur_accepte_les_champs_optionnels_absents()
    {
        var historique = new HistoriqueScolaire(Guid.NewGuid(), Guid.NewGuid(), "2024-2025", "École X", "CM2");

        Assert.Null(historique.MoyenneGenerale);
        Assert.Null(historique.Rang);
        Assert.Null(historique.Decision);
    }

    [Theory]
    [InlineData("", "École X", "CM2")]
    [InlineData("2024-2025", "", "CM2")]
    [InlineData("2024-2025", "École X", "")]
    public void Constructeur_refuse_les_champs_obligatoires_vides(string anneeScolaire, string nomEtablissement, string niveauClasse)
    {
        Assert.Throws<DomainException>(() => new HistoriqueScolaire(Guid.NewGuid(), Guid.NewGuid(), anneeScolaire, nomEtablissement, niveauClasse));
    }

    [Fact]
    public void Constructeur_refuse_un_eleveId_vide()
    {
        Assert.Throws<DomainException>(() => new HistoriqueScolaire(Guid.NewGuid(), Guid.Empty, "2024-2025", "École X", "CM2"));
    }
}
