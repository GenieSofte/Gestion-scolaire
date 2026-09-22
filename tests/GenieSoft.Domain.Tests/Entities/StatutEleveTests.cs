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

    [Fact]
    public void Constructeur_accepte_un_code_de_exactement_50_caracteres()
    {
        var code = new string('a', 50);
        var statut = new StatutEleve(code, "Libelle", systeme: true, etablissementId: null);
        Assert.Equal(code, statut.Code);
    }

    [Fact]
    public void Constructeur_refuse_un_code_de_51_caracteres()
    {
        var code = new string('a', 51);
        Assert.Throws<DomainException>(() => new StatutEleve(code, "Libelle", systeme: true, etablissementId: null));
    }

    [Fact]
    public void Constructeur_accepte_un_libelle_de_exactement_100_caracteres()
    {
        var libelle = new string('a', 100);
        var statut = new StatutEleve("CODE", libelle, systeme: true, etablissementId: null);
        Assert.Equal(libelle, statut.Libelle);
    }

    [Fact]
    public void Constructeur_refuse_un_libelle_de_101_caracteres()
    {
        var libelle = new string('a', 101);
        Assert.Throws<DomainException>(() => new StatutEleve("CODE", libelle, systeme: true, etablissementId: null));
    }
}
