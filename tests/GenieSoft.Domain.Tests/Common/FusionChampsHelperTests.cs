using System.Text.Json;
using GenieSoft.Domain.Common;
using Xunit;

namespace GenieSoft.Domain.Tests.Common;

public class FusionChampsHelperTests
{
    private static JsonElement VersJsonElement(object valeur) =>
        JsonSerializer.SerializeToElement(valeur);

    [Fact]
    public void AppliquerChangement_applique_un_champ_jamais_vu_localement()
    {
        var entite = new EntiteDeTest("Ancien", 1);
        var champs = new Dictionary<string, JsonElement> { ["Nom"] = VersJsonElement("Nouveau") };
        var horodatages = new Dictionary<string, DateTime> { ["Nom"] = DateTime.UtcNow };

        var resultat = FusionChampsHelper.AppliquerChangement(entite, champs, horodatages);

        Assert.False(resultat.AUnConflit);
        Assert.Equal("Nouveau", entite.Nom);
        Assert.Equal(horodatages["Nom"], entite.ObtenirHorodatagesChamps()["Nom"]);
    }

    [Fact]
    public void AppliquerChangement_applique_un_champ_entrant_plus_recent()
    {
        var entite = new EntiteDeTest("Ancien", 1);
        entite.DefinirHorodatagesChamps(new Dictionary<string, DateTime> { ["Nom"] = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) });
        var champs = new Dictionary<string, JsonElement> { ["Nom"] = VersJsonElement("Nouveau") };
        var horodatages = new Dictionary<string, DateTime> { ["Nom"] = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc) };

        var resultat = FusionChampsHelper.AppliquerChangement(entite, champs, horodatages);

        Assert.False(resultat.AUnConflit);
        Assert.Equal("Nouveau", entite.Nom);
    }

    [Fact]
    public void AppliquerChangement_ignore_un_champ_entrant_plus_ancien()
    {
        var entite = new EntiteDeTest("Actuel", 1);
        var horodatageActuel = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);
        entite.DefinirHorodatagesChamps(new Dictionary<string, DateTime> { ["Nom"] = horodatageActuel });
        var champs = new Dictionary<string, JsonElement> { ["Nom"] = VersJsonElement("Perime") };
        var horodatages = new Dictionary<string, DateTime> { ["Nom"] = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) };

        var resultat = FusionChampsHelper.AppliquerChangement(entite, champs, horodatages);

        Assert.False(resultat.AUnConflit);
        Assert.Equal("Actuel", entite.Nom);
    }

    [Fact]
    public void AppliquerChangement_detecte_un_conflit_meme_horodatage_valeurs_differentes()
    {
        var entite = new EntiteDeTest("ValeurLocale", 1);
        var horodatage = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc);
        entite.DefinirHorodatagesChamps(new Dictionary<string, DateTime> { ["Nom"] = horodatage });
        var champs = new Dictionary<string, JsonElement> { ["Nom"] = VersJsonElement("ValeurDistante") };
        var horodatages = new Dictionary<string, DateTime> { ["Nom"] = horodatage };

        var resultat = FusionChampsHelper.AppliquerChangement(entite, champs, horodatages);

        Assert.True(resultat.AUnConflit);
        var conflit = Assert.Single(resultat.Conflits);
        Assert.Equal("Nom", conflit.NomChamp);
        Assert.Equal("ValeurLocale", conflit.ValeurLocale);
        Assert.Equal("ValeurDistante", conflit.ValeurEntrante);
        Assert.Equal("ValeurLocale", entite.Nom);
    }

    [Fact]
    public void AppliquerChangement_ignore_un_nom_de_champ_inconnu()
    {
        var entite = new EntiteDeTest("Ancien", 1);
        var champs = new Dictionary<string, JsonElement> { ["ChampInexistant"] = VersJsonElement("valeur") };
        var horodatages = new Dictionary<string, DateTime> { ["ChampInexistant"] = DateTime.UtcNow };

        var resultat = FusionChampsHelper.AppliquerChangement(entite, champs, horodatages);

        Assert.False(resultat.AUnConflit);
    }

    [Fact]
    public void CreerEtAppliquer_construit_une_entite_avec_l_id_fourni_et_les_champs_appliques()
    {
        var id = Guid.NewGuid();
        var champs = new Dictionary<string, JsonElement>
        {
            ["Nom"] = VersJsonElement("Nouveau"),
            ["Quantite"] = VersJsonElement(7),
        };
        var horodatages = new Dictionary<string, DateTime>
        {
            ["Nom"] = DateTime.UtcNow,
            ["Quantite"] = DateTime.UtcNow,
        };

        var entite = (EntiteDeTest)FusionChampsHelper.CreerEtAppliquer(typeof(EntiteDeTest), id, champs, horodatages);

        Assert.Equal(id, entite.Id);
        Assert.Equal("Nouveau", entite.Nom);
        Assert.Equal(7, entite.Quantite);
    }

    [Fact]
    public void ExtraireChamps_ne_retourne_que_les_noms_de_champs_demandes()
    {
        var entite = new EntiteDeTest("Valeur", 3);

        var champs = FusionChampsHelper.ExtraireChamps(entite, ["Nom"]);

        Assert.Single(champs);
        Assert.Equal("Valeur", champs["Nom"].Deserialize<string>());
    }
}
