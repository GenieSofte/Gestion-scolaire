using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Tests.Entities;

public class PeriodeFraisTests
{
    [Fact]
    public void Constructeur_cree_une_periode_systeme_valide()
    {
        var periode = new PeriodeFrais("ANNUEL", "Annuel", systeme: true, etablissementId: null);

        Assert.NotEqual(Guid.Empty, periode.Id);
        Assert.Equal("ANNUEL", periode.Code);
        Assert.Equal("Annuel", periode.Libelle);
        Assert.True(periode.Systeme);
        Assert.Null(periode.EtablissementId);
    }

    [Fact]
    public void Constructeur_cree_une_periode_etablissement_valide()
    {
        var etablissementId = Guid.NewGuid();
        var periode = new PeriodeFrais("TRIM1", "Trimestre 1", systeme: false, etablissementId: etablissementId);

        Assert.False(periode.Systeme);
        Assert.Equal(etablissementId, periode.EtablissementId);
    }

    [Fact]
    public void Constructeur_refuse_code_vide()
    {
        Assert.Throws<DomainException>(() => new PeriodeFrais("", "Libelle", true, null));
    }

    [Fact]
    public void Constructeur_refuse_libelle_vide()
    {
        Assert.Throws<DomainException>(() => new PeriodeFrais("CODE", "", true, null));
    }

    [Fact]
    public void Constructeur_refuse_systeme_avec_etablissement()
    {
        Assert.Throws<DomainException>(() => new PeriodeFrais("CODE", "Libelle", systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_non_systeme_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new PeriodeFrais("CODE", "Libelle", systeme: false, etablissementId: null));
    }

    [Fact]
    public void Constructeur_accepte_un_code_de_exactement_50_caracteres()
    {
        var code = new string('a', 50);
        var periode = new PeriodeFrais(code, "Libelle", systeme: true, etablissementId: null);
        Assert.Equal(code, periode.Code);
    }

    [Fact]
    public void Constructeur_refuse_un_code_de_51_caracteres()
    {
        var code = new string('a', 51);
        Assert.Throws<DomainException>(() => new PeriodeFrais(code, "Libelle", systeme: true, etablissementId: null));
    }

    [Fact]
    public void Constructeur_accepte_un_libelle_de_exactement_150_caracteres()
    {
        var libelle = new string('a', 150);
        var periode = new PeriodeFrais("CODE", libelle, systeme: true, etablissementId: null);
        Assert.Equal(libelle, periode.Libelle);
    }

    [Fact]
    public void Constructeur_refuse_un_libelle_de_151_caracteres()
    {
        var libelle = new string('a', 151);
        Assert.Throws<DomainException>(() => new PeriodeFrais("CODE", libelle, systeme: true, etablissementId: null));
    }

    // ---------- Renommer (RAPPORT.md §100, Phase 1) ----------

    [Fact]
    public void Renommer_change_le_libelle_mais_jamais_le_code()
    {
        var periode = new PeriodeFrais("TRIMESTRE_1", "Trimestre un", systeme: false, etablissementId: Guid.NewGuid());
        var maintenant = new DateTime(2026, 10, 15, 9, 0, 0, DateTimeKind.Utc);

        periode.Renommer("Trimestre 1", maintenant);

        Assert.Equal("Trimestre 1", periode.Libelle);
        Assert.Equal("TRIMESTRE_1", periode.Code);
        Assert.Equal(maintenant, periode.DateModification);
    }

    [Fact]
    public void Renommer_refuse_une_periode_fournie_par_GenieSoft()
    {
        var periode = new PeriodeFrais("ANNUEL", "Annuel", systeme: true, etablissementId: null);

        var erreur = Assert.Throws<DomainException>(() => periode.Renommer("Autre", DateTime.UtcNow));

        Assert.Contains("fournie par GénieSchool", erreur.Message);
        Assert.Equal("Annuel", periode.Libelle);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Renommer_refuse_un_libelle_vide(string libelle)
    {
        var periode = new PeriodeFrais("MENSUEL", "Mensuel", systeme: false, etablissementId: Guid.NewGuid());

        Assert.Throws<DomainException>(() => periode.Renommer(libelle, DateTime.UtcNow));
        Assert.Equal("Mensuel", periode.Libelle);
    }
}
