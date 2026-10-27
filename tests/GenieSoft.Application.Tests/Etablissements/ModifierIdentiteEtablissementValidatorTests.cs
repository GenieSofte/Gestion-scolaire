using GenieSoft.Application.Etablissements.Commands.ModifierIdentiteEtablissement;
using Xunit;

namespace GenieSoft.Application.Tests.Etablissements;

/// <summary>L'Api masque les messages du domaine : la couleur de la carte (RAPPORT.md §127.6-B) est donc vérifiée ici, avec un message clair.</summary>
public class ModifierIdentiteEtablissementValidatorTests
{
    private static ModifierIdentiteEtablissementCommand Commande(string? couleur) =>
        new(Guid.NewGuid(), "CS Le Sahel", null, null, null, null, null, null, null, null, CouleurCarte: couleur);

    [Theory]
    [InlineData(null)]
    [InlineData("indigo")]
    [InlineData(" Bleu-Nuit ")]
    public void Une_des_six_teintes_ou_aucune_couleur_est_acceptee(string? couleur)
    {
        Assert.True(new ModifierIdentiteEtablissementValidator().Validate(Commande(couleur)).IsValid);
    }

    [Fact]
    public void Une_couleur_hors_des_six_teintes_est_refusee_avec_un_message_clair()
    {
        var resultat = new ModifierIdentiteEtablissementValidator().Validate(Commande("rose"));

        var erreur = Assert.Single(resultat.Errors);
        Assert.Equal(
            "La couleur de la carte doit être l'une des six teintes proposées (vert, bleu nuit, bordeaux, terre, ardoise, indigo).",
            erreur.ErrorMessage);
    }
}
