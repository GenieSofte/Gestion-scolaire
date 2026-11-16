using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Tests.Entities;

public class TypeFraisTests
{
    [Fact]
    public void Constructeur_cree_un_type_frais_systeme_valide()
    {
        var type = new TypeFrais("Frais de scolarité", "SCOLARITE", obligatoire: true, recurrent: true, montantDefaut: 50000m, systeme: true, etablissementId: null);

        Assert.NotEqual(Guid.Empty, type.Id);
        Assert.Equal("Frais de scolarité", type.Nom);
        Assert.Equal("SCOLARITE", type.Code);
        Assert.True(type.Obligatoire);
        Assert.True(type.Recurrent);
        Assert.Equal(50000m, type.MontantDefaut);
        Assert.True(type.Systeme);
        Assert.Null(type.EtablissementId);
    }

    [Fact]
    public void Constructeur_cree_un_type_frais_etablissement_valide()
    {
        var etablissementId = Guid.NewGuid();
        var type = new TypeFrais("Frais de cantine", null, obligatoire: false, recurrent: false, montantDefaut: null, systeme: false, etablissementId: etablissementId);

        Assert.False(type.Systeme);
        Assert.Equal(etablissementId, type.EtablissementId);
        Assert.Null(type.Code);
        Assert.Null(type.MontantDefaut);
    }

    [Fact]
    public void Constructeur_refuse_nom_vide()
    {
        Assert.Throws<DomainException>(() => new TypeFrais("", null, false, false, null, true, null));
    }

    [Fact]
    public void Constructeur_refuse_systeme_avec_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeFrais("Test", null, false, false, null, systeme: true, etablissementId: Guid.NewGuid()));
    }

    [Fact]
    public void Constructeur_refuse_non_systeme_sans_etablissement()
    {
        Assert.Throws<DomainException>(() => new TypeFrais("Test", null, false, false, null, systeme: false, etablissementId: null));
    }

    [Fact]
    public void Constructeur_refuse_montant_defaut_negatif_ou_nul()
    {
        Assert.Throws<DomainException>(() => new TypeFrais("Test", null, false, false, 0m, true, null));
        Assert.Throws<DomainException>(() => new TypeFrais("Test", null, false, false, -10m, true, null));
    }

    [Fact]
    public void Constructeur_accepte_un_nom_de_exactement_150_caracteres()
    {
        var nom = new string('a', 150);
        var type = new TypeFrais(nom, null, false, false, null, true, null);
        Assert.Equal(nom, type.Nom);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_de_151_caracteres()
    {
        var nom = new string('a', 151);
        Assert.Throws<DomainException>(() => new TypeFrais(nom, null, false, false, null, true, null));
    }

    [Fact]
    public void Constructeur_accepte_un_code_de_exactement_50_caracteres()
    {
        var code = new string('a', 50);
        var type = new TypeFrais("Nom", code, false, false, null, true, null);
        Assert.Equal(code, type.Code);
    }

    [Fact]
    public void Constructeur_refuse_un_code_de_51_caracteres()
    {
        var code = new string('a', 51);
        Assert.Throws<DomainException>(() => new TypeFrais("Nom", code, false, false, null, true, null));
    }

    [Fact]
    public void Constructeur_accepte_un_montant_defaut_de_exactement_9999999999_99()
    {
        var type = new TypeFrais("Nom", null, false, false, 9_999_999_999.99m, true, null);
        Assert.Equal(9_999_999_999.99m, type.MontantDefaut);
    }

    [Fact]
    public void Constructeur_refuse_un_montant_defaut_trop_grand()
    {
        Assert.Throws<DomainException>(() => new TypeFrais("Nom", null, false, false, 10_000_000_000m, true, null));
    }

    // ---------- Renommer (RAPPORT.md §100, Phase 1) ----------

    [Fact]
    public void Renommer_change_le_nom_et_la_date_de_modification()
    {
        var type = new TypeFrais("Scolarite", null, true, true, null, systeme: false, etablissementId: Guid.NewGuid());
        var maintenant = new DateTime(2026, 10, 15, 9, 0, 0, DateTimeKind.Utc);

        type.Renommer("Scolarité", maintenant);

        Assert.Equal("Scolarité", type.Nom);
        Assert.Equal(maintenant, type.DateModification);
    }

    [Fact]
    public void Renommer_refuse_un_type_fourni_par_GenieSoft()
    {
        var type = new TypeFrais("Frais de scolarité", "SCOLARITE", true, true, null, systeme: true, etablissementId: null);

        var erreur = Assert.Throws<DomainException>(() => type.Renommer("Autre", DateTime.UtcNow));

        Assert.Contains("fourni par GénieSchool", erreur.Message);
        Assert.Equal("Frais de scolarité", type.Nom);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Renommer_refuse_un_nom_vide(string nom)
    {
        var type = new TypeFrais("Cantine", null, true, true, null, systeme: false, etablissementId: Guid.NewGuid());

        Assert.Throws<DomainException>(() => type.Renommer(nom, DateTime.UtcNow));
        Assert.Equal("Cantine", type.Nom);
    }

    [Fact]
    public void Renommer_refuse_un_nom_de_151_caracteres()
    {
        var type = new TypeFrais("Cantine", null, true, true, null, systeme: false, etablissementId: Guid.NewGuid());

        Assert.Throws<DomainException>(() => type.Renommer(new string('a', 151), DateTime.UtcNow));
    }

    // ---------- Payé à chaque période / une seule fois par an ----------

    [Fact]
    public void DefinirRecurrence_passe_un_type_en_annuel_et_date_la_modification()
    {
        var type = new TypeFrais("Inscription", null, true, true, null, systeme: false, etablissementId: Guid.NewGuid());
        var maintenant = new DateTime(2026, 11, 16, 9, 0, 0, DateTimeKind.Utc);

        type.DefinirRecurrence(false, maintenant);

        Assert.False(type.Recurrent);
        Assert.Equal(maintenant, type.DateModification);
    }

    [Fact]
    public void DefinirRecurrence_sans_changement_ne_touche_pas_la_date()
    {
        var type = new TypeFrais("Cantine", null, true, true, null, systeme: false, etablissementId: Guid.NewGuid());

        type.DefinirRecurrence(true, DateTime.UtcNow);

        Assert.Null(type.DateModification);
    }

    [Fact]
    public void DefinirRecurrence_refuse_un_type_fourni_par_GenieSoft()
    {
        var type = new TypeFrais("Frais de scolarité", "SCOLARITE", true, true, null, systeme: true, etablissementId: null);

        Assert.Throws<DomainException>(() => type.DefinirRecurrence(false, DateTime.UtcNow));
        Assert.True(type.Recurrent);
    }
}
