using GenieSoft.Application.ReferentielPays.Commands.CreerPays;
using GenieSoft.Domain.Entities;
using Xunit;

namespace GenieSoft.Application.Tests.ReferentielPays;

/// <summary>Le dashboard affiche ces messages tels quels : un message clair par champ, tous ensemble (RAPPORT.md §127.10).</summary>
public class FichePaysValidatorTests
{
    private readonly CreerPaysValidator _validateur = new();

    private static FichePays Fiche() =>
        new("Mali", "République du Mali", "Un peuple – Un but – Une foi", "#14b53a;#FCD116;#CE1126",
            "Ministère de l'Éducation nationale", null, "AE", ["Bamako", "Kayes"], "XOF", "Français", "DEC");

    private string[] Erreurs(string code, FichePays fiche) =>
        _validateur.Validate(new CreerPaysCommand(code, fiche)).Errors.Select(e => e.ErrorMessage).ToArray();

    [Fact]
    public void Fiche_complete_et_code_en_minuscules_sont_acceptes() =>
        Assert.Empty(Erreurs(" ml ", Fiche()));

    [Theory]
    [InlineData("")]
    [InlineData("M")]
    [InlineData("MALI")]
    [InlineData("M1")]
    public void Code_qui_n_est_pas_un_code_ISO_est_refuse(string code) =>
        Assert.Contains("Le code du pays doit être son code ISO : deux ou trois lettres (ex. NE, ML).", Erreurs(code, Fiche()));

    [Fact]
    public void Champs_obligatoires_vides_donnent_chacun_leur_message()
    {
        var erreurs = Erreurs("ML", Fiche() with { Nom = " ", IntituleEtat = "", MinistereEducation = "", Devise = "", LangueOfficielle = "" });

        Assert.Contains("Le nom du pays est obligatoire.", erreurs);
        Assert.Contains(erreurs, e => e.StartsWith("L'intitulé officiel de l'État est obligatoire", StringComparison.Ordinal));
        Assert.Contains("Le ministère de l'enseignement général est obligatoire.", erreurs);
        Assert.Contains("La monnaie est obligatoire (ex. XOF).", erreurs);
        Assert.Contains("La langue officielle est obligatoire.", erreurs);
    }

    [Fact]
    public void Valeur_trop_longue_indique_le_champ_et_la_limite() =>
        Assert.Contains("Le sigle de la direction régionale ne peut pas dépasser 30 caractères.",
            Erreurs("ML", Fiche() with { LibelleDirectionRegionale = new string('D', 31) }));

    [Theory]
    [InlineData("rouge")]
    [InlineData("#14B53A;#FCD116;#CE1126;#000000")]
    [InlineData("#14B53")]
    public void Couleurs_mal_ecrites_sont_refusees(string couleurs) =>
        Assert.Contains(Erreurs("ML", Fiche() with { CouleursDrapeau = couleurs }), e => e.StartsWith("Les couleurs du drapeau", StringComparison.Ordinal));

    [Fact]
    public void Region_en_double_est_signalee_par_son_nom() =>
        Assert.Contains("La région « Kayes » figure plusieurs fois dans la liste.",
            Erreurs("ML", Fiche() with { Regions = ["Bamako", "Kayes", " kayes "] }));

    [Fact]
    public void Trop_de_regions_sont_refusees() =>
        Assert.Contains($"Un pays ne peut pas avoir plus de {Pays.NombreRegionsMax} régions.",
            Erreurs("ML", Fiche() with { Regions = Enumerable.Range(1, Pays.NombreRegionsMax + 1).Select(i => $"Région {i}").ToList() }));

    [Fact]
    public void Aucun_message_technique_n_est_produit()
    {
        var erreurs = Erreurs("1", Fiche() with { Nom = "", CouleursDrapeau = "x", Regions = ["A", "a"] });

        Assert.NotEmpty(erreurs);
        Assert.DoesNotContain(erreurs, e => e.Contains("must", StringComparison.OrdinalIgnoreCase) || e.Contains("'Fiche", StringComparison.Ordinal));
    }
}
