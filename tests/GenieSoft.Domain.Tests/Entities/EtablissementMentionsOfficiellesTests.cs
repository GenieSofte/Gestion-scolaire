using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

/// <summary>Copie de la fiche du pays dans l'établissement et mentions officielles saisies par l'école (RAPPORT.md §127.10).</summary>
public class EtablissementMentionsOfficiellesTests
{
    private static readonly DateTime Maintenant = new(2026, 10, 23, 9, 0, 0, DateTimeKind.Utc);

    private static Pays Niger(string intituleEtat = "République du Niger", IReadOnlyList<string>? regions = null) =>
        new("NE", new FichePays("Niger", intituleEtat, "Fraternité – Travail – Progrès", "#E05206;#FFFFFF;#0DB02B",
            "Ministère de l'Éducation nationale", "Ministère de l'Enseignement professionnel et technique", "D.R.E.S",
            regions ?? ["Maradi", "Tahoua"], "XOF", "Français", null));

    private static Etablissement EtablissementDe(Pays pays, string? region = null)
    {
        var etablissement = new Etablissement(pays.Id, "Complexe scolaire Babari", Secteur.Prive);
        if (region is not null)
            etablissement.ModifierIdentite("Complexe scolaire Babari", "Tahoua", region, null, null, null, null, null, null, Maintenant);
        return etablissement;
    }

    [Fact]
    public void AppliquerPays_copie_les_donnees_du_pays_et_initialise_les_mentions()
    {
        var pays = Niger();
        var etablissement = EtablissementDe(pays, region: "Tahoua");

        etablissement.AppliquerPays(pays, initialiserMentions: true, Maintenant);

        Assert.Equal("Niger", etablissement.NomPays);
        Assert.Equal("#E05206;#FFFFFF;#0DB02B", etablissement.CouleursDrapeau);
        Assert.Equal(["Maradi", "Tahoua"], etablissement.ListeRegionsPays);
        Assert.Equal("D.R.E.S", etablissement.LibelleDirectionRegionalePays);
        Assert.Equal("République du Niger", etablissement.IntituleEtat);
        Assert.Equal("Fraternité – Travail – Progrès", etablissement.DeviseNationale);
        Assert.Equal("Ministère de l'Éducation nationale", etablissement.MinistereGeneral);
        Assert.Equal("Ministère de l'Enseignement professionnel et technique", etablissement.MinistereProfessionnel);
        Assert.Equal("D.R.E.S / Tahoua", etablissement.DirectionRegionale);
        Assert.Equal(Maintenant, etablissement.DateModification);
    }

    [Fact]
    public void AppliquerPays_sans_initialiser_ne_touche_pas_aux_mentions_saisies_par_l_ecole()
    {
        var pays = Niger();
        var etablissement = EtablissementDe(pays);
        etablissement.AppliquerPays(pays, initialiserMentions: true, Maintenant);
        etablissement.ModifierMentionsOfficielles("République du Niger", null, "Ministère des Enseignements secondaires", null,
            "DREN / Zinder", Maintenant);

        pays.Modifier(new FichePays("Niger", "République du Niger", "Fraternité – Travail – Progrès", "#E05206;#FFFFFF;#0DB02B",
            "Ministère de l'Éducation nationale", null, "D.R.E.S", ["Agadez", "Zinder"], "XOF", "Français", null), Maintenant);
        etablissement.AppliquerPays(pays, initialiserMentions: false, Maintenant.AddDays(1));

        Assert.Equal(["Agadez", "Zinder"], etablissement.ListeRegionsPays);
        Assert.Equal("Ministère des Enseignements secondaires", etablissement.MinistereGeneral);
        Assert.Null(etablissement.DeviseNationale);
        Assert.Equal("DREN / Zinder", etablissement.DirectionRegionale);
    }

    [Fact]
    public void AppliquerPays_refuse_un_autre_pays_que_celui_de_l_etablissement()
    {
        var etablissement = EtablissementDe(Niger());

        var erreur = Assert.Throws<DomainException>(() => etablissement.AppliquerPays(Niger(), initialiserMentions: true, Maintenant));

        Assert.Contains("pays", erreur.Message);
    }

    [Fact]
    public void AppliquerPays_sans_region_ne_propose_que_le_libelle_de_la_direction()
    {
        var pays = Niger();
        var etablissement = EtablissementDe(pays);

        etablissement.AppliquerPays(pays, initialiserMentions: true, Maintenant);

        Assert.Equal("D.R.E.S", etablissement.DirectionRegionale);
    }

    [Theory]
    [InlineData("D.R.E.S", "Maradi", "D.R.E.S / Maradi")]
    [InlineData("D.R.E.S", " ", "D.R.E.S")]
    [InlineData(null, "Maradi", null)]
    [InlineData("  ", null, null)]
    public void ProposerDirectionRegionale_assemble_le_libelle_et_la_region(string? libelle, string? region, string? attendu)
    {
        Assert.Equal(attendu, Etablissement.ProposerDirectionRegionale(libelle, region));
    }

    [Fact]
    public void ModifierMentionsOfficielles_enregistre_les_mentions_rognees()
    {
        var etablissement = EtablissementDe(Niger());

        etablissement.ModifierMentionsOfficielles("  République du Niger ", " Fraternité – Travail – Progrès ",
            " Ministère de l'Éducation nationale ", "  ", " D.R.E.S / Maradi ", Maintenant);

        Assert.Equal("République du Niger", etablissement.IntituleEtat);
        Assert.Equal("Fraternité – Travail – Progrès", etablissement.DeviseNationale);
        Assert.Equal("Ministère de l'Éducation nationale", etablissement.MinistereGeneral);
        Assert.Null(etablissement.MinistereProfessionnel);
        Assert.Equal("D.R.E.S / Maradi", etablissement.DirectionRegionale);
        Assert.Equal(Maintenant, etablissement.DateModification);
    }

    [Fact]
    public void ModifierMentionsOfficielles_refuse_un_intitule_de_l_etat_vide()
    {
        var etablissement = EtablissementDe(Niger());

        var erreur = Assert.Throws<DomainException>(() =>
            etablissement.ModifierMentionsOfficielles(" ", null, null, null, null, Maintenant));

        Assert.Contains("intitulé officiel de l'État", erreur.Message);
    }

    [Theory]
    [InlineData(101, 0, 0, 0)]
    [InlineData(10, 101, 0, 0)]
    [InlineData(10, 0, 251, 0)]
    [InlineData(10, 0, 0, 101)]
    public void ModifierMentionsOfficielles_refuse_une_mention_trop_longue(int intitule, int devise, int ministere, int direction)
    {
        var etablissement = EtablissementDe(Niger());

        Assert.Throws<DomainException>(() => etablissement.ModifierMentionsOfficielles(
            new string('i', intitule), new string('d', devise), new string('m', ministere), null, new string('r', direction), Maintenant));
    }

    [Fact]
    public void ModifierMentionsOfficielles_refuse_un_ministere_professionnel_trop_long()
    {
        var etablissement = EtablissementDe(Niger());

        Assert.Throws<DomainException>(() => etablissement.ModifierMentionsOfficielles(
            "République du Niger", null, null, new string('m', 251), null, Maintenant));
    }

    [Fact]
    public void ModifierIdentite_ramene_la_region_a_l_orthographe_de_la_liste_du_pays()
    {
        var pays = Niger();
        var etablissement = EtablissementDe(pays);
        etablissement.AppliquerPays(pays, initialiserMentions: true, Maintenant);

        etablissement.ModifierIdentite("Complexe scolaire Babari", "Tahoua", "  tahoua ", null, null, null, null, null, null, Maintenant);

        Assert.Equal("Tahoua", etablissement.Region);
    }

    [Fact]
    public void ModifierIdentite_garde_une_region_absente_de_la_liste_du_pays()
    {
        var pays = Niger();
        var etablissement = EtablissementDe(pays);
        etablissement.AppliquerPays(pays, initialiserMentions: true, Maintenant);

        etablissement.ModifierIdentite("Complexe scolaire Babari", "Mirriah", "  Mirriah ", null, null, null, null, null, null, Maintenant);

        Assert.Equal("Mirriah", etablissement.Region);
    }

    [Fact]
    public void ModifierIdentite_accepte_toute_region_quand_le_pays_n_a_pas_de_liste()
    {
        var pays = Niger(regions: []);
        var etablissement = EtablissementDe(pays);
        etablissement.AppliquerPays(pays, initialiserMentions: true, Maintenant);

        etablissement.ModifierIdentite("Complexe scolaire Babari", null, "Région du fleuve", null, null, null, null, null, null, Maintenant);

        Assert.Equal("Région du fleuve", etablissement.Region);
    }

    [Fact]
    public void ListeRegionsPays_est_vide_tant_que_le_pays_n_a_pas_ete_applique()
    {
        Assert.Empty(EtablissementDe(Niger()).ListeRegionsPays);
    }

    // ---------- Couleur de la carte scolaire (RAPPORT.md §127.6-B, lot 2) ----------

    [Fact]
    public void La_carte_est_verte_par_defaut()
    {
        Assert.Equal(CouleursCarteScolaire.Vert, EtablissementDe(Niger()).CouleurCarte);
    }

    [Fact]
    public void ModifierCouleurCarte_accepte_une_des_six_teintes()
    {
        var etablissement = EtablissementDe(Niger());

        etablissement.ModifierCouleurCarte(" bleu-nuit ", Maintenant);

        Assert.Equal(CouleursCarteScolaire.BleuNuit, etablissement.CouleurCarte);
        Assert.Equal(Maintenant, etablissement.DateModification);
        Assert.Equal(6, CouleursCarteScolaire.Toutes.Count);
    }

    [Fact]
    public void ModifierCouleurCarte_refuse_une_teinte_hors_liste()
    {
        var etablissement = EtablissementDe(Niger());

        var erreur = Assert.Throws<DomainException>(() => etablissement.ModifierCouleurCarte("rose", Maintenant));

        Assert.Equal("La couleur de la carte doit être une des teintes proposées ou un code couleur à 6 chiffres, par exemple #1F4D3A.", erreur.Message);
        Assert.Equal(CouleursCarteScolaire.Vert, etablissement.CouleurCarte);
    }

    [Theory]
    [InlineData("#c0392b", "#C0392B")]
    [InlineData(" fa0 ", "#FFAA00")]
    public void ModifierCouleurCarte_accepte_une_couleur_libre_normalisee(string saisie, string attendue)
    {
        var etablissement = EtablissementDe(Niger());

        etablissement.ModifierCouleurCarte(saisie, Maintenant);

        Assert.Equal(attendue, etablissement.CouleurCarte);
    }

    [Fact]
    public void ModifierCouleurCarte_sans_valeur_revient_au_vert()
    {
        var etablissement = EtablissementDe(Niger());
        etablissement.ModifierCouleurCarte(CouleursCarteScolaire.Bordeaux, Maintenant);

        etablissement.ModifierCouleurCarte(null, Maintenant);

        Assert.Equal(CouleursCarteScolaire.Vert, etablissement.CouleurCarte);
    }
}
