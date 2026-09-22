using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class StatutEnseignantTests
{
    [Fact]
    public void Constructeur_cree_un_statut_systeme_sans_etablissement()
    {
        var statut = new StatutEnseignant("TITULAIRE", "Titulaire", systeme: true, etablissementId: null);

        Assert.NotEqual(Guid.Empty, statut.Id);
        Assert.Equal("TITULAIRE", statut.Code);
        Assert.True(statut.Systeme);
        Assert.Null(statut.EtablissementId);
    }

    [Fact]
    public void Constructeur_refuse_un_statut_systeme_avec_un_etablissement()
    {
        Assert.Throws<DomainException>(() => new StatutEnseignant("TITULAIRE", "Titulaire", systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_un_statut_personnalise_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new StatutEnseignant("LOCAL", "Statut local", systeme: false, etablissementId: null));
    }

    [Fact]
    public void Constructeur_accepte_un_code_de_exactement_50_caracteres()
    {
        var code = new string('a', 50);
        var statut = new StatutEnseignant(code, "Libelle", systeme: true, etablissementId: null);
        Assert.Equal(code, statut.Code);
    }

    [Fact]
    public void Constructeur_refuse_un_code_de_51_caracteres()
    {
        var code = new string('a', 51);
        Assert.Throws<DomainException>(() => new StatutEnseignant(code, "Libelle", systeme: true, etablissementId: null));
    }

    [Fact]
    public void Constructeur_accepte_un_libelle_de_exactement_100_caracteres()
    {
        var libelle = new string('a', 100);
        var statut = new StatutEnseignant("CODE", libelle, systeme: true, etablissementId: null);
        Assert.Equal(libelle, statut.Libelle);
    }

    [Fact]
    public void Constructeur_refuse_un_libelle_de_101_caracteres()
    {
        var libelle = new string('a', 101);
        Assert.Throws<DomainException>(() => new StatutEnseignant("CODE", libelle, systeme: true, etablissementId: null));
    }
}
