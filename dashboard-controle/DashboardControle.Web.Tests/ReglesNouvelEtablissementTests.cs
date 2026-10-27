using DashboardControle.Web.Services;
using Xunit;

namespace DashboardControle.Web.Tests;

/// <summary>Création d'un établissement depuis le dashboard : un message propre à chaque champ, jamais un message global
/// (RAPPORT.md §128).</summary>
public class ReglesNouvelEtablissementTests
{
    private static readonly string[] Codes = ["NE", "ML"];

    [Fact]
    public void Une_saisie_complete_ne_porte_aucune_erreur()
    {
        var erreurs = ReglesNouvelEtablissement.Verifier("ML", Codes, "Lycée de Kayes", 0, "admin.kayes", "MotDePasseSolide123!", "Awa Traoré");

        Assert.Empty(erreurs);
    }

    [Fact]
    public void Chaque_champ_vide_a_son_propre_message()
    {
        var erreurs = ReglesNouvelEtablissement.Verifier(null, Codes, " ", 0, "", null, "  ");

        Assert.Equal("Choisissez le pays de l'établissement dans la liste.", erreurs["CodePays"]);
        Assert.Equal("Le nom de l'établissement est obligatoire.", erreurs["NomEtablissement"]);
        Assert.Equal("Le nom d'utilisateur de l'administrateur est obligatoire.", erreurs["NomUtilisateurAdmin"]);
        Assert.Equal("Le mot de passe de l'administrateur est obligatoire.", erreurs["MotDePasseAdmin"]);
        Assert.Equal("Le nom complet de l'administrateur est obligatoire.", erreurs["NomCompletAdmin"]);
        Assert.Equal(5, erreurs.Count);
    }

    [Fact]
    public void Les_bornes_et_les_choix_hors_liste_sont_signales_precisement()
    {
        var erreurs = ReglesNouvelEtablissement.Verifier(
            "XX", Codes, new string('a', 201), 7, new string('b', 101), "court", new string('c', 201));

        Assert.Equal("Ce pays n'est pas dans le référentiel : choisissez-le dans la liste.", erreurs["CodePays"]);
        Assert.Equal("Le nom de l'établissement ne peut pas dépasser 200 caractères.", erreurs["NomEtablissement"]);
        Assert.Equal("Choisissez le secteur : public ou privé.", erreurs["Secteur"]);
        Assert.Equal("Le nom d'utilisateur de l'administrateur ne peut pas dépasser 100 caractères.", erreurs["NomUtilisateurAdmin"]);
        Assert.Equal("Le mot de passe doit contenir au moins 12 caractères (il en a 5).", erreurs["MotDePasseAdmin"]);
        Assert.Equal("Le nom complet de l'administrateur ne peut pas dépasser 200 caractères.", erreurs["NomCompletAdmin"]);
    }
}
