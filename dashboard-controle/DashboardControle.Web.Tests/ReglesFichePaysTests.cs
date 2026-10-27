using DashboardControle.Web.Services;
using Xunit;

namespace DashboardControle.Web.Tests;

public class ReglesFichePaysTests
{
    private static SaisieFichePays Saisie() => new()
    {
        Code = " ml ",
        Nom = "Mali",
        IntituleEtat = "République du Mali",
        Couleur1 = "#14b53a",
        Couleur2 = "#FCD116",
        Couleur3 = "#CE1126",
        MinistereEducation = "Ministère de l'Éducation nationale",
        LibelleDirectionRegionale = "AE",
        Regions = "Bamako\r\nKayes\r\n\r\n  Sikasso  ",
        Devise = "XOF",
        LangueOfficielle = "Français",
    };

    [Fact]
    public void Fiche_correcte_est_acceptee_et_normalisee()
    {
        var saisie = Saisie();

        Assert.Empty(ReglesFichePays.Verifier(saisie, verifierCode: true));
        var fiche = saisie.VersFiche();
        Assert.Equal("ML", saisie.CodeNormalise);
        Assert.Equal("#14B53A;#FCD116;#CE1126", fiche.CouleursDrapeau);
        Assert.Equal(["Bamako", "Kayes", "Sikasso"], fiche.Regions);
        Assert.Null(fiche.DeviseNationale);
    }

    [Fact]
    public void Chaque_champ_fautif_a_son_message()
    {
        var saisie = Saisie();
        saisie.Code = "M1";
        saisie.Nom = " ";
        saisie.IntituleEtat = null;
        saisie.Couleur2 = "jaune";
        saisie.LibelleDirectionRegionale = new string('D', 31);
        saisie.Regions = "Kayes\nkayes";

        var erreurs = ReglesFichePays.Verifier(saisie, verifierCode: true);

        Assert.Equal("Le code du pays doit être son code ISO : deux ou trois lettres (ex. NE, ML).", erreurs[nameof(SaisieFichePays.Code)]);
        Assert.Equal("Le nom du pays est obligatoire.", erreurs[nameof(SaisieFichePays.Nom)]);
        Assert.StartsWith("L'intitulé officiel de l'État est obligatoire", erreurs[nameof(SaisieFichePays.IntituleEtat)]);
        Assert.Equal("La deuxième couleur doit s'écrire « #RRGGBB » (ex. #E05206).", erreurs[nameof(SaisieFichePays.Couleur2)]);
        Assert.Equal("Le sigle de la direction régionale ne peut pas dépasser 30 caractères.", erreurs[nameof(SaisieFichePays.LibelleDirectionRegionale)]);
        Assert.Equal("La région « Kayes » figure plusieurs fois dans la liste.", erreurs[nameof(SaisieFichePays.Regions)]);
    }

    [Fact]
    public void Le_code_n_est_pas_verifie_en_modification()
    {
        var saisie = Saisie();
        saisie.Code = null;

        Assert.Empty(ReglesFichePays.Verifier(saisie, verifierCode: false));
    }

    [Fact]
    public void Trop_de_regions_sont_refusees()
    {
        var saisie = Saisie();
        saisie.Regions = string.Join('\n', Enumerable.Range(1, ReglesFichePays.NombreRegionsMax + 1).Select(i => $"Région {i}"));

        Assert.Equal($"Un pays ne peut pas avoir plus de {ReglesFichePays.NombreRegionsMax} régions.",
            ReglesFichePays.Verifier(saisie, verifierCode: false)[nameof(SaisieFichePays.Regions)]);
    }

    [Fact]
    public void Depuis_une_fiche_lue_reprend_toutes_les_valeurs()
    {
        var lue = new PaysLecture("NE", "Niger", "République du Niger", "Fraternité – Travail – Progrès", "#E05206;#FFFFFF;#0DB02B",
            "Ministère de l'Éducation Nationale", "Ministère de l'Enseignement Professionnel et Technique", "D.R.E.S",
            ["Maradi", "Tahoua"], "XOF", "Français", "OBEECS", 4);

        var saisie = SaisieFichePays.Depuis(lue);

        Assert.Equal("#FFFFFF", saisie.Couleur2);
        Assert.Equal("Maradi\nTahoua", saisie.Regions);
        Assert.Equal(lue.MinistereEnseignementProfessionnel, saisie.VersFiche().MinistereEnseignementProfessionnel);
    }
}
