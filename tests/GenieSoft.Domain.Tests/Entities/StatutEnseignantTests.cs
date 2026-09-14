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
}
