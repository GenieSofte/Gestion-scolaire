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

    [Fact]
    public void Modifier_met_a_jour_le_code_et_le_libelle_d_un_type_personnalise()
    {
        var etablissementId = Guid.NewGuid();
        var type = new TypeEvaluation("TP", "Travaux pratiques", systeme: false, etablissementId);
        var maintenant = DateTime.UtcNow;

        type.Modifier("TP2", "Travaux pratiques (v2)", maintenant);

        Assert.Equal("TP2", type.Code);
        Assert.Equal("Travaux pratiques (v2)", type.Libelle);
        Assert.Equal(maintenant, type.DateModification);
    }

    [Fact]
    public void Modifier_refuse_de_toucher_un_type_systeme()
    {
        var type = new TypeEvaluation("DEVOIR", "Devoir", systeme: true, etablissementId: null);

        Assert.Throws<DomainException>(() => type.Modifier("DEVOIR2", "Devoir 2", DateTime.UtcNow));
    }

    [Fact]
    public void Modifier_refuse_un_code_ou_libelle_vide()
    {
        var type = new TypeEvaluation("TP", "Travaux pratiques", systeme: false, etablissementId: Guid.NewGuid());

        Assert.Throws<DomainException>(() => type.Modifier("", "Travaux pratiques", DateTime.UtcNow));
        Assert.Throws<DomainException>(() => type.Modifier("TP", "", DateTime.UtcNow));
    }

    [Fact]
    public void MarquerSupprime_archive_le_type()
    {
        var type = new TypeEvaluation("TP", "Travaux pratiques", systeme: false, etablissementId: Guid.NewGuid());
        var utilisateurId = Guid.NewGuid();
        var maintenant = DateTime.UtcNow;

        type.MarquerSupprime(utilisateurId, maintenant);

        Assert.True(type.EstSupprime);
        Assert.Equal(maintenant, type.SupprimeLe);
        Assert.Equal(utilisateurId, type.SupprimeParId);
    }
}
