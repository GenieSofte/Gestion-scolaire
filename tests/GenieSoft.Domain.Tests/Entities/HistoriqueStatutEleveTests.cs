using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class HistoriqueStatutEleveTests
{
    [Fact]
    public void Constructeur_cree_une_entree_avec_les_valeurs_fournies()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var changePar = Guid.NewGuid();
        var maintenant = new DateTime(2026, 9, 6, 10, 0, 0, DateTimeKind.Utc);

        var entree = new HistoriqueStatutEleve(etablissementId, eleveId, "INSCRIT", "SUSPENDU", maintenant, changePar);

        Assert.Equal(etablissementId, entree.EtablissementId);
        Assert.Equal(eleveId, entree.EleveId);
        Assert.Equal("INSCRIT", entree.AncienStatut);
        Assert.Equal("SUSPENDU", entree.NouveauStatut);
        Assert.Equal(changePar, entree.ChangePar);
        Assert.Equal(maintenant, entree.DateCreation);
    }

    [Fact]
    public void Constructeur_accepte_changePar_absent()
    {
        var entree = new HistoriqueStatutEleve(Guid.NewGuid(), Guid.NewGuid(), "INSCRIT", "SUSPENDU", DateTime.UtcNow);

        Assert.Null(entree.ChangePar);
    }

    [Fact]
    public void Constructeur_refuse_un_eleveId_vide()
    {
        Assert.Throws<DomainException>(() => new HistoriqueStatutEleve(Guid.NewGuid(), Guid.Empty, "INSCRIT", "SUSPENDU", DateTime.UtcNow));
    }

    [Theory]
    [InlineData("", "SUSPENDU")]
    [InlineData("INSCRIT", "")]
    public void Constructeur_refuse_les_statuts_vides(string ancienStatut, string nouveauStatut)
    {
        Assert.Throws<DomainException>(() => new HistoriqueStatutEleve(Guid.NewGuid(), Guid.NewGuid(), ancienStatut, nouveauStatut, DateTime.UtcNow));
    }
}
