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
}
