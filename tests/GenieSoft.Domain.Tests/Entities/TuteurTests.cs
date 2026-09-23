using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class TuteurTests
{
    [Fact]
    public void Constructeur_cree_un_tuteur_avec_les_valeurs_fournies()
    {
        var etablissementId = Guid.NewGuid();

        var tuteur = new Tuteur(etablissementId, "Amadou", "Souley", "90112233", "Père", "91223344", estPayeur: true);

        Assert.Equal(etablissementId, tuteur.EtablissementId);
        Assert.Equal("Amadou", tuteur.Prenom);
        Assert.Equal("Souley", tuteur.Nom);
        Assert.Equal("90112233", tuteur.TelephonePrincipal);
        Assert.Equal("Père", tuteur.LienParente);
        Assert.Equal("91223344", tuteur.TelephoneSecondaire);
        Assert.True(tuteur.EstPayeur);
        Assert.NotEqual(Guid.Empty, tuteur.Id);
    }

    [Fact]
    public void Constructeur_accepte_les_champs_optionnels_absents()
    {
        var tuteur = new Tuteur(Guid.NewGuid(), "Amadou", "Souley", "90112233");

        Assert.Null(tuteur.LienParente);
        Assert.Null(tuteur.TelephoneSecondaire);
        Assert.False(tuteur.EstPayeur);
    }

    [Theory]
    [InlineData("", "Souley", "90112233")]
    [InlineData("Amadou", "", "90112233")]
    [InlineData("Amadou", "Souley", "")]
    public void Constructeur_refuse_les_champs_obligatoires_vides(string prenom, string nom, string telephonePrincipal)
    {
        Assert.Throws<DomainException>(() => new Tuteur(Guid.NewGuid(), prenom, nom, telephonePrincipal));
    }

    [Fact]
    public void Constructeur_accepte_un_prenom_de_exactement_100_caracteres()
    {
        var prenom = new string('a', 100);
        var tuteur = new Tuteur(Guid.NewGuid(), prenom, "Souley", "90112233");
        Assert.Equal(prenom, tuteur.Prenom);
    }

    [Fact]
    public void Constructeur_refuse_un_prenom_de_101_caracteres()
    {
        var prenom = new string('a', 101);
        Assert.Throws<DomainException>(() => new Tuteur(Guid.NewGuid(), prenom, "Souley", "90112233"));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_de_exactement_100_caracteres()
    {
        var nom = new string('a', 100);
        var tuteur = new Tuteur(Guid.NewGuid(), "Amadou", nom, "90112233");
        Assert.Equal(nom, tuteur.Nom);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_de_101_caracteres()
    {
        var nom = new string('a', 101);
        Assert.Throws<DomainException>(() => new Tuteur(Guid.NewGuid(), "Amadou", nom, "90112233"));
    }

    [Fact]
    public void Constructeur_accepte_un_lien_parente_de_exactement_50_caracteres()
    {
        var lienParente = new string('a', 50);
        var tuteur = new Tuteur(Guid.NewGuid(), "Amadou", "Souley", "90112233", lienParente: lienParente);
        Assert.Equal(lienParente, tuteur.LienParente);
    }

    [Fact]
    public void Constructeur_refuse_un_lien_parente_de_51_caracteres()
    {
        var lienParente = new string('a', 51);
        Assert.Throws<DomainException>(() => new Tuteur(Guid.NewGuid(), "Amadou", "Souley", "90112233", lienParente: lienParente));
    }

    [Fact]
    public void Constructeur_accepte_un_telephone_principal_de_exactement_20_caracteres()
    {
        var telephone = new string('9', 20);
        var tuteur = new Tuteur(Guid.NewGuid(), "Amadou", "Souley", telephone);
        Assert.Equal(telephone, tuteur.TelephonePrincipal);
    }

    [Fact]
    public void Constructeur_refuse_un_telephone_principal_de_21_caracteres()
    {
        var telephone = new string('9', 21);
        Assert.Throws<DomainException>(() => new Tuteur(Guid.NewGuid(), "Amadou", "Souley", telephone));
    }

    [Fact]
    public void Constructeur_accepte_un_telephone_secondaire_de_exactement_20_caracteres()
    {
        var telephone = new string('9', 20);
        var tuteur = new Tuteur(Guid.NewGuid(), "Amadou", "Souley", "90112233", telephoneSecondaire: telephone);
        Assert.Equal(telephone, tuteur.TelephoneSecondaire);
    }

    [Fact]
    public void Constructeur_refuse_un_telephone_secondaire_de_21_caracteres()
    {
        var telephone = new string('9', 21);
        Assert.Throws<DomainException>(() => new Tuteur(Guid.NewGuid(), "Amadou", "Souley", "90112233", telephoneSecondaire: telephone));
    }
}
