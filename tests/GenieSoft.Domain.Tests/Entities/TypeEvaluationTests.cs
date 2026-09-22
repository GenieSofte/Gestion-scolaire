using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class TypeEvaluationTests
{
    [Fact]
    public void Constructeur_cree_un_type_evaluation_systeme_sans_etablissement()
    {
        var type = new TypeEvaluation("DEVOIR", "Devoir", systeme: true, etablissementId: null);

        Assert.NotEqual(Guid.Empty, type.Id);
        Assert.Equal("DEVOIR", type.Code);
        Assert.True(type.Systeme);
        Assert.Null(type.EtablissementId);
    }

    [Fact]
    public void Constructeur_refuse_un_type_systeme_avec_un_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeEvaluation("DEVOIR", "Devoir", systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_un_type_personnalise_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeEvaluation("LOCAL", "Type local", systeme: false, etablissementId: null));
    }

    [Fact]
    public void Constructeur_accepte_un_code_de_exactement_50_caracteres()
    {
        var code = new string('a', 50);
        var type = new TypeEvaluation(code, "Libelle", systeme: true, etablissementId: null);
        Assert.Equal(code, type.Code);
    }

    [Fact]
    public void Constructeur_refuse_un_code_de_51_caracteres()
    {
        var code = new string('a', 51);
        Assert.Throws<DomainException>(() => new TypeEvaluation(code, "Libelle", systeme: true, etablissementId: null));
    }

    [Fact]
    public void Constructeur_accepte_un_libelle_de_exactement_100_caracteres()
    {
        var libelle = new string('a', 100);
        var type = new TypeEvaluation("CODE", libelle, systeme: true, etablissementId: null);
        Assert.Equal(libelle, type.Libelle);
    }

    [Fact]
    public void Constructeur_refuse_un_libelle_de_101_caracteres()
    {
        var libelle = new string('a', 101);
        Assert.Throws<DomainException>(() => new TypeEvaluation("CODE", libelle, systeme: true, etablissementId: null));
    }
}
