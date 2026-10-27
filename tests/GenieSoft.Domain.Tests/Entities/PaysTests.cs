using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class PaysTests
{
    private static FichePays FicheNiger(
        string nom = "Niger", string intituleEtat = "République du Niger", string? couleurs = "#E05206;#FFFFFF;#0DB02B",
        IReadOnlyList<string>? regions = null, string? libelleDirection = "D.R.E.S") =>
        new(nom, intituleEtat, "Fraternité – Travail – Progrès", couleurs,
            "Ministère de l'Éducation nationale", "Ministère de l'Enseignement professionnel et technique", libelleDirection,
            regions ?? ["Agadez", "Diffa", "Dosso", "Maradi", "Niamey", "Tahoua", "Tillabéri", "Zinder"],
            "XOF", "Français", "OBEECS");

    [Fact]
    public void Constructeur_enregistre_toute_la_fiche()
    {
        var pays = new Pays("NE", FicheNiger());

        Assert.Equal("NE", pays.Code);
        Assert.Equal("Niger", pays.Nom);
        Assert.Equal("République du Niger", pays.IntituleEtat);
        Assert.Equal("Fraternité – Travail – Progrès", pays.DeviseNationale);
        Assert.Equal("#E05206;#FFFFFF;#0DB02B", pays.CouleursDrapeau);
        Assert.Equal("Ministère de l'Éducation nationale", pays.MinistereEducation);
        Assert.Equal("Ministère de l'Enseignement professionnel et technique", pays.MinistereEnseignementProfessionnel);
        Assert.Equal("D.R.E.S", pays.LibelleDirectionRegionale);
        Assert.Equal(8, pays.ListeRegions.Count);
        Assert.Equal("XOF", pays.Devise);
    }

    [Theory]
    [InlineData("")]
    [InlineData("N")]
    [InlineData("niger")]
    [InlineData("N3")]
    public void Constructeur_refuse_un_code_qui_n_est_pas_un_code_iso(string code)
    {
        var erreur = Assert.Throws<DomainException>(() => new Pays(code, FicheNiger()));

        Assert.Contains("code", erreur.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Constructeur_met_le_code_en_majuscules()
    {
        Assert.Equal("ML", new Pays(" ml ", FicheNiger()).Code);
    }

    [Fact]
    public void Constructeur_refuse_un_intitule_de_l_etat_vide()
    {
        var erreur = Assert.Throws<DomainException>(() => new Pays("NE", FicheNiger(intituleEtat: " ")));

        Assert.Contains("intitulé officiel de l'État", erreur.Message);
    }

    [Fact]
    public void Constructeur_refuse_un_nom_trop_long()
    {
        Assert.Throws<DomainException>(() => new Pays("NE", FicheNiger(nom: new string('a', 101))));
    }

    [Theory]
    [InlineData("rouge")]
    [InlineData("#E05206;#FFF")]
    [InlineData("#E05206;#FFFFFF;#0DB02B;#000000")]
    [InlineData("E05206")]
    public void Constructeur_refuse_des_couleurs_mal_ecrites(string couleurs)
    {
        var erreur = Assert.Throws<DomainException>(() => new Pays("NE", FicheNiger(couleurs: couleurs)));

        Assert.Contains("couleurs", erreur.Message);
    }

    [Fact]
    public void Constructeur_normalise_les_couleurs()
    {
        var pays = new Pays("NE", FicheNiger(couleurs: " #e05206 ; #ffffff;#0db02b "));

        Assert.Equal("#E05206;#FFFFFF;#0DB02B", pays.CouleursDrapeau);
    }

    [Fact]
    public void Constructeur_accepte_un_pays_sans_couleurs_ni_regions()
    {
        var pays = new Pays("ML", FicheNiger(couleurs: null, regions: []));

        Assert.Null(pays.CouleursDrapeau);
        Assert.Empty(pays.ListeRegions);
        Assert.Null(pays.Regions);
    }

    [Fact]
    public void Constructeur_nettoie_les_regions_et_garde_leur_ordre()
    {
        var pays = new Pays("NE", FicheNiger(regions: ["  Zinder ", "", "Agadez"]));

        Assert.Equal(["Zinder", "Agadez"], pays.ListeRegions);
    }

    [Fact]
    public void Constructeur_refuse_une_region_en_double()
    {
        var erreur = Assert.Throws<DomainException>(() => new Pays("NE", FicheNiger(regions: ["Maradi", "maradi"])));

        Assert.Contains("Maradi", erreur.Message);
    }

    [Fact]
    public void Constructeur_refuse_plus_de_60_regions()
    {
        var regions = Enumerable.Range(1, 61).Select(i => $"Région {i}").ToList();

        Assert.Throws<DomainException>(() => new Pays("NE", FicheNiger(regions: regions)));
    }

    [Fact]
    public void Constructeur_refuse_une_region_trop_longue()
    {
        Assert.Throws<DomainException>(() => new Pays("NE", FicheNiger(regions: [new string('r', 101)])));
    }

    [Fact]
    public void Constructeur_refuse_un_libelle_de_direction_regionale_trop_long()
    {
        Assert.Throws<DomainException>(() => new Pays("NE", FicheNiger(libelleDirection: new string('d', 31))));
    }

    [Fact]
    public void Modifier_remplace_la_fiche_sans_changer_le_code()
    {
        var pays = new Pays("NE", FicheNiger());
        var maintenant = new DateTime(2026, 10, 23, 9, 0, 0, DateTimeKind.Utc);

        pays.Modifier(FicheNiger(intituleEtat: "République du Niger (modifiée)", regions: ["Niamey"]), maintenant);

        Assert.Equal("NE", pays.Code);
        Assert.Equal("République du Niger (modifiée)", pays.IntituleEtat);
        Assert.Equal(["Niamey"], pays.ListeRegions);
        Assert.Equal(maintenant, pays.DateModification);
    }

    [Fact]
    public void Modifier_valide_comme_a_la_creation()
    {
        var pays = new Pays("NE", FicheNiger());

        Assert.Throws<DomainException>(() => pays.Modifier(FicheNiger(intituleEtat: ""), DateTime.UtcNow));
        Assert.Equal("République du Niger", pays.IntituleEtat);
    }
}
