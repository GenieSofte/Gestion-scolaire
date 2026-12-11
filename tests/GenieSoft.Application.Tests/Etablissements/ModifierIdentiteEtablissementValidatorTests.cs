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
    [InlineData("#1f4d3a")]
    [InlineData("C0392B")]
    public void Une_teinte_proposee_une_couleur_libre_ou_aucune_couleur_est_acceptee(string? couleur)
    {
        Assert.True(new ModifierIdentiteEtablissementValidator().Validate(Commande(couleur)).IsValid);
    }

    [Theory]
    [InlineData("rose")]
    [InlineData("#12345G")]
    [InlineData("#1234")]
    public void Une_couleur_illisible_est_refusee_avec_un_message_clair(string couleur)
    {
        var resultat = new ModifierIdentiteEtablissementValidator().Validate(Commande(couleur));

        var erreur = Assert.Single(resultat.Errors);
        Assert.Equal(
            "La couleur de la carte doit être une des teintes proposées ou un code couleur à 6 chiffres, par exemple #1F4D3A.",
            erreur.ErrorMessage);
    }
}
