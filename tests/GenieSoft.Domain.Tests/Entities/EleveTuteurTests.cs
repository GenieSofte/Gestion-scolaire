using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class EleveTuteurTests
{
    [Fact]
    public void Constructeur_cree_une_liaison_avec_les_valeurs_fournies()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var tuteurId = Guid.NewGuid();

        var liaison = new EleveTuteur(etablissementId, eleveId, tuteurId, contactUrgence: true, ordrePriorite: 1);

        Assert.Equal(etablissementId, liaison.EtablissementId);
        Assert.Equal(eleveId, liaison.EleveId);
        Assert.Equal(tuteurId, liaison.TuteurId);
        Assert.True(liaison.ContactUrgence);
        Assert.Equal(1, liaison.OrdrePriorite);
        Assert.NotEqual(Guid.Empty, liaison.Id);
    }

    [Fact]
    public void Constructeur_accepte_ordrePriorite_absent()
    {
        var liaison = new EleveTuteur(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        Assert.False(liaison.ContactUrgence);
        Assert.Null(liaison.OrdrePriorite);
    }

    [Fact]
    public void Constructeur_refuse_un_eleveId_vide()
    {
        Assert.Throws<DomainException>(() => new EleveTuteur(Guid.NewGuid(), Guid.Empty, Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_un_tuteurId_vide()
    {
        Assert.Throws<DomainException>(() => new EleveTuteur(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty));
    }
}
