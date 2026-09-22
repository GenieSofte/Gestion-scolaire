using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class TypeFiliereTests
{
    [Fact]
    public void Constructeur_cree_un_type_filiere_systeme_sans_etablissement()
    {
        var type = new TypeFiliere("SERIE_C", "Série C", systeme: true, etablissementId: null);

        Assert.NotEqual(Guid.Empty, type.Id);
        Assert.Equal("SERIE_C", type.Code);
        Assert.Equal("Série C", type.Nom);
        Assert.True(type.Systeme);
        Assert.Null(type.EtablissementId);
    }

    [Fact]
    public void Constructeur_refuse_un_type_systeme_avec_un_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeFiliere("SERIE_C", "Série C", systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_un_type_personnalise_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeFiliere("LOCAL", "Filière locale", systeme: false, etablissementId: null));
    }

    [Fact]
    public void Constructeur_refuse_un_code_vide()
    {
        Assert.Throws<DomainException>(() => new TypeFiliere("", "Série C", systeme: true, etablissementId: null));
    }

    [Fact]
    public void Constructeur_accepte_un_code_de_exactement_50_caracteres()
    {
        var code = new string('a', 50);
        var type = new TypeFiliere(code, "Nom", systeme: true, etablissementId: null);
        Assert.Equal(code, type.Code);
    }

    [Fact]
    public void Constructeur_refuse_un_code_de_51_caracteres()
    {
        var code = new string('a', 51);
        Assert.Throws<DomainException>(() => new TypeFiliere(code, "Nom", systeme: true, etablissementId: null));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_de_exactement_100_caracteres()
    {
        var nom = new string('a', 100);
        var type = new TypeFiliere("CODE", nom, systeme: true, etablissementId: null);
        Assert.Equal(nom, type.Nom);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_de_101_caracteres()
    {
        var nom = new string('a', 101);
        Assert.Throws<DomainException>(() => new TypeFiliere("CODE", nom, systeme: true, etablissementId: null));
    }
}
