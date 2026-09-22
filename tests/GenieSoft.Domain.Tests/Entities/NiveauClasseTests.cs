using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class NiveauClasseTests
{
    [Fact]
    public void Constructeur_cree_un_niveau_de_classe_valide()
    {
        var etablissementId = Guid.NewGuid();

        var niveau = new NiveauClasse(etablissementId, "6ème", Cycle.College);

        Assert.NotEqual(Guid.Empty, niveau.Id);
        Assert.Equal(etablissementId, niveau.EtablissementId);
        Assert.Equal("6ème", niveau.Nom);
        Assert.Equal(Cycle.College, niveau.Cycle);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_vide()
    {
        Assert.Throws<DomainException>(() => new NiveauClasse(Guid.NewGuid(), "", Cycle.Primaire));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_de_exactement_50_caracteres()
    {
        var nom = new string('a', 50);
        var niveau = new NiveauClasse(Guid.NewGuid(), nom, Cycle.Primaire);
        Assert.Equal(nom, niveau.Nom);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_de_51_caracteres()
    {
        var nom = new string('a', 51);
        Assert.Throws<DomainException>(() => new NiveauClasse(Guid.NewGuid(), nom, Cycle.Primaire));
    }
}
