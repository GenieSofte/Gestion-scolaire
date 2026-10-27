using System;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>En-tête commun des documents officiels, tiré des mentions officielles de l'école (RAPPORT.md §127.10) : plus aucun pays
/// écrit en dur.</summary>
public class EnteteEtablissementDocumentTests
{
    private static EtablissementApiDto Etablissement(
        string? intitule = "République du Mali", string? devise = "Un peuple – Un but – Une foi",
        string? ministere = "Ministère de l'Éducation nationale", string? ministerePro = "Ministère de l'Emploi et de la Formation professionnelle",
        string? direction = "AE / Kayes") => new(
        Guid.NewGuid(), "Lycée de Kayes", SecteurApi.Public, "Kayes", "Kayes", null, null, null, null, null, null, 10m, 5, 60, true, true,
        NomPays: "Mali", IntituleEtat: intitule, DeviseNationale: devise, MinistereGeneral: ministere, MinistereProfessionnel: ministerePro,
        DirectionRegionale: direction);

    [Fact]
    public void L_en_tete_reprend_l_intitule_la_devise_et_la_tutelle_de_l_ecole()
    {
        var entete = EnteteEtablissementDocument.Construire(Etablissement(), "2026-2027");

        Assert.Equal("RÉPUBLIQUE DU MALI", entete.LignePays);
        Assert.Equal("Un peuple – Un but – Une foi", entete.LigneDevise);
        Assert.Equal("Ministère de l'Éducation nationale  ·  AE / Kayes", entete.LigneTutelle);
        Assert.True(entete.AUneLignePays && entete.AUneLigneDevise && entete.AUneLigneTutelle);
    }

    [Fact]
    public void Sans_mentions_l_en_tete_n_invente_aucun_pays()
    {
        var entete = EnteteEtablissementDocument.Construire(Etablissement(null, null, null, null, null), "2026-2027");

        Assert.Equal(string.Empty, entete.LignePays);
        Assert.False(entete.AUneLignePays);
        Assert.False(entete.AUneLigneDevise);
        Assert.False(entete.AUneLigneTutelle);
        Assert.Empty(entete.Lignes);
    }

    [Fact]
    public void La_tutelle_se_rabat_sur_le_ministere_professionnel_si_le_general_manque()
    {
        var entete = EnteteEtablissementDocument.Construire(Etablissement(ministere: " ", direction: null), "2026-2027");

        Assert.Equal("Ministère de l'Emploi et de la Formation professionnelle", entete.LigneTutelle);
    }

    [Fact]
    public void Le_bulletin_professionnel_prend_les_mentions_officielles_quand_le_modele_n_a_pas_ses_propres_lignes()
    {
        var entete = EnteteEtablissementDocument.Construire(Etablissement(), "2026-2027", []);

        Assert.Equal(["RÉPUBLIQUE DU MALI", "Ministère de l'Emploi et de la Formation professionnelle", "AE / Kayes"], entete.Lignes);
    }

    [Fact]
    public void Les_lignes_du_modele_de_bulletin_restent_prioritaires()
    {
        var entete = EnteteEtablissementDocument.Construire(Etablissement(), "2026-2027", ["Office de la formation", "Centre agréé"]);

        Assert.Equal(["Office de la formation", "Centre agréé"], entete.Lignes);
    }
}
