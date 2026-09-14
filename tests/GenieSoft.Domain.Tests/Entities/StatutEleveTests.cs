using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class StatutEleveTests
{
    [Fact]
    public void Constructeur_cree_un_statut_systeme_sans_etablissement()
    {
        var statut = new StatutEleve("INSCRIT", "Inscrit", systeme: true, etablissementId: null);

        Assert.NotEqual(Guid.Empty, statut.Id);
        Assert.Equal("INSCRIT", statut.Code);
        Assert.True(statut.Systeme);
        Assert.Null(statut.EtablissementId);
    }

    [Fact]
    public void Constructeur_refuse_un_statut_systeme_avec_un_etablissement()
    {
        Assert.Throws<DomainException>(() => new StatutEleve("INSCRIT", "Inscrit", systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_un_statut_personnalise_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new StatutEleve("LOCAL", "Statut local", systeme: false, etablissementId: null));
    }
}
