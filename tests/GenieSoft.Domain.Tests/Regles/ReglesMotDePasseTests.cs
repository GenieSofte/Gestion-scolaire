using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

/// <summary>Règles d'un nouveau mot de passe (RAPPORT.md §102, lot 1A) : une seule définition pour le formulaire de Paramètres, le service local, la première connexion et l'amorçage.</summary>
public class ReglesMotDePasseTests
{
    private const string Bon = "Cartable-Bleu-2026";

    private const string MessageTropLong = "Le nouveau mot de passe ne doit pas dépasser 128 caractères.";

    [Fact]
    public void Un_mot_de_passe_correct_est_accepte()
    {
        Assert.True(ReglesMotDePasse.Valider(Bon, "AncienSecret-77", "mtraore").EstValide);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("            ")]
    public void Un_mot_de_passe_vide_ou_fait_d_espaces_est_refuse(string? saisie)
    {
        Assert.Equal("Saisissez un nouveau mot de passe.", ReglesMotDePasse.Valider(saisie).Erreur(ReglesMotDePasse.ChampNouveau));
    }

    [Fact]
    public void Un_mot_de_passe_d_un_caractere_est_refuse_avec_sa_longueur()
    {
        Assert.Equal("Le nouveau mot de passe doit contenir au moins 12 caractères (il en a 1).", ReglesMotDePasse.Valider("a").Erreur(ReglesMotDePasse.ChampNouveau));
    }

    [Fact]
    public void La_limite_basse_est_de_12_caracteres()
    {
        Assert.False(ReglesMotDePasse.Valider("Cartable-B1").EstValide);
        Assert.True(ReglesMotDePasse.Valider("Cartable-B12").EstValide);
    }

    [Fact]
    public void La_limite_haute_est_de_128_caracteres()
    {
        var exactement128 = new string('a', 128);
        var trop = new string('a', 129);

        // 128 caractères ne sont pas refusés POUR LEUR LONGUEUR (ils le sont ici pour leur simplicité) ; 129 le sont.
        Assert.NotEqual(MessageTropLong, ReglesMotDePasse.Valider(exactement128).Erreur(ReglesMotDePasse.ChampNouveau));
        Assert.Equal(MessageTropLong, ReglesMotDePasse.Valider(trop).Erreur(ReglesMotDePasse.ChampNouveau));
    }

    [Fact]
    public void Un_mot_de_passe_identique_a_l_actuel_est_refuse()
    {
        Assert.Equal("Le nouveau mot de passe doit être différent de l'actuel.", ReglesMotDePasse.Valider(Bon, Bon).Erreur("Nouveau"));
    }

    [Fact]
    public void La_comparaison_avec_l_actuel_respecte_la_casse()
    {
        Assert.True(ReglesMotDePasse.Valider(Bon.ToUpperInvariant(), Bon).EstValide);
    }

    [Fact]
    public void Un_mot_de_passe_contenant_l_identifiant_est_refuse_sans_tenir_compte_de_la_casse_ni_des_accents()
    {
        Assert.Equal("Le nouveau mot de passe ne doit pas contenir votre identifiant.", ReglesMotDePasse.Valider("Cartable-MTRAORE-2026", null, "mtraore").Erreur("Nouveau"));
        Assert.Equal("Le nouveau mot de passe ne doit pas contenir votre identifiant.", ReglesMotDePasse.Valider("Cartable-Sékou-2026", null, "sekou").Erreur("Nouveau"));
    }

    [Fact]
    public void Un_identifiant_de_deux_lettres_n_est_pas_cherche()
    {
        Assert.True(ReglesMotDePasse.Valider("Cartable-Bleu-2026", null, "ar").EstValide);
    }

    [Theory]
    [InlineData("aaaaaaaaaaaa")]
    [InlineData("abababababab")]
    [InlineData("abcabcabcabc")]
    [InlineData("Ab12Ab12Ab12")]
    [InlineData("123456789012")]
    [InlineData("987654321098")]
    [InlineData("abcdefghijkl")]
    [InlineData("Xk123456yzqq")]
    public void Un_mot_de_passe_evident_est_refuse(string saisie)
    {
        Assert.StartsWith("Ce mot de passe est trop simple", ReglesMotDePasse.Valider(saisie).Erreur("Nouveau"));
    }

    [Theory]
    [InlineData("Motdepasse2026!")]
    [InlineData("MOT DE PASSE 123")]
    [InlineData("azerty-uiop-123")]
    [InlineData("Administrateur#2026")]
    [InlineData("P@ssword-123456")]
    public void Un_mot_de_passe_courant_est_refuse_meme_decore_de_chiffres_et_de_symboles(string saisie)
    {
        Assert.StartsWith("Ce mot de passe est trop simple", ReglesMotDePasse.Valider(saisie).Erreur("Nouveau"));
    }

    [Fact]
    public void Une_phrase_de_passe_ordinaire_n_est_pas_prise_pour_un_mot_courant()
    {
        Assert.True(ReglesMotDePasse.Valider("Le grand cartable bleu de Moussa").EstValide);
    }

    [Fact]
    public void Le_sujet_des_messages_peut_etre_change_pour_l_amorcage()
    {
        Assert.Equal("Le mot de passe doit contenir au moins 12 caractères (il en a 3).", ReglesMotDePasse.Valider("abc", sujet: "Le mot de passe").Erreur("Nouveau"));
    }

    [Fact]
    public void La_confirmation_est_exigee_puis_comparee()
    {
        Assert.Equal("Confirmez le nouveau mot de passe.", ReglesMotDePasse.ErreurConfirmation(Bon, ""));
        Assert.Equal("Les deux mots de passe ne correspondent pas.", ReglesMotDePasse.ErreurConfirmation(Bon, Bon + "x"));
        Assert.Null(ReglesMotDePasse.ErreurConfirmation(Bon, Bon));
    }

    [Fact]
    public void Les_criteres_sont_tous_non_satisfaits_tant_que_rien_n_est_saisi()
    {
        var criteres = ReglesMotDePasse.Evaluer("", "ancien", "mtraore");

        Assert.Equal(4, criteres.Count);
        Assert.All(criteres, c => Assert.False(c.Satisfait));
    }

    [Fact]
    public void Les_criteres_se_cochent_au_fil_de_la_saisie()
    {
        var court = ReglesMotDePasse.Evaluer("abc", "ancien", "mtraore");
        Assert.False(court[0].Satisfait);
        Assert.True(court[1].Satisfait);
        Assert.True(court[2].Satisfait);
        Assert.False(court[3].Satisfait);

        var bon = ReglesMotDePasse.Evaluer(Bon, "ancien", "mtraore");
        Assert.All(bon, c => Assert.True(c.Satisfait));
    }

    [Fact]
    public void Les_criteres_signalent_l_actuel_et_l_identifiant()
    {
        Assert.False(ReglesMotDePasse.Evaluer(Bon, Bon)[1].Satisfait);
        Assert.False(ReglesMotDePasse.Evaluer("Cartable-mtraore-26", null, "mtraore")[2].Satisfait);
    }
}
