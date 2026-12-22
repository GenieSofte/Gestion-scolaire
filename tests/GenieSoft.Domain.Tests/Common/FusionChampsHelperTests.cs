using System.Text.Json;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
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

    /// <summary>§245 : deux postes hors ligne changent la même note ; l'ordre de leurs envois ne change pas le résultat.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void La_meme_note_changee_sur_deux_postes_hors_ligne_garde_la_plus_recente_quel_que_soit_l_ordre(bool posteAEnPremier)
    {
        var note = new Note(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), valeur: 10m);
        note.DefinirHorodatagesChamps(new Dictionary<string, DateTime> { [nameof(Note.Valeur)] = new DateTime(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc) });
        var posteA = (Valeur: 12m, Le: new DateTime(2026, 3, 2, 10, 0, 0, DateTimeKind.Utc));
        var posteB = (Valeur: 15m, Le: new DateTime(2026, 3, 2, 10, 5, 0, DateTimeKind.Utc));

        foreach (var (valeur, le) in posteAEnPremier ? new[] { posteA, posteB } : new[] { posteB, posteA })
            Assert.False(FusionChampsHelper.AppliquerChangement(note,
                new Dictionary<string, JsonElement> { [nameof(Note.Valeur)] = VersJsonElement(valeur) },
                new Dictionary<string, DateTime> { [nameof(Note.Valeur)] = le }).AUnConflit);

        Assert.Equal(15m, note.Valeur);
        Assert.Equal(posteB.Le, note.ObtenirHorodatagesChamps()[nameof(Note.Valeur)]);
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
    public void CreerEtAppliquer_horodate_la_date_de_creation()
    {
        // DateCreation est exclue du suivi des changements : elle n'arrive
        // jamais dans les champs entrants, donc CreerEtAppliquer doit la poser
        // lui-même — sinon l'entité reçue par synchronisation est persistée
        // avec DateTime.MinValue.
        var avant = DateTime.UtcNow;

        var entite = FusionChampsHelper.CreerEtAppliquer(
            typeof(EntiteDeTest),
            Guid.NewGuid(),
            new Dictionary<string, JsonElement> { ["Nom"] = VersJsonElement("Nouveau") },
            new Dictionary<string, DateTime> { ["Nom"] = DateTime.UtcNow });

        Assert.NotEqual(default, entite.DateCreation);
        Assert.InRange(entite.DateCreation, avant, DateTime.UtcNow);
    }

    [Fact]
    public void CreerEtAppliquer_applique_un_champ_a_setter_non_public_comme_Version()
    {
        // Contrôle empirique du mécanisme dont dépend Utilisateur.Version :
        // une propriété à getter public / setter privé, présente dans les
        // champs entrants, DOIT être posée par réflexion.
        var entite = (EntiteDeTest)FusionChampsHelper.CreerEtAppliquer(
            typeof(EntiteDeTest),
            Guid.NewGuid(),
            new Dictionary<string, JsonElement> { ["Quantite"] = VersJsonElement(1) },
            new Dictionary<string, DateTime> { ["Quantite"] = DateTime.UtcNow });

        Assert.Equal(1, entite.Quantite);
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
