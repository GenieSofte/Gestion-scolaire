using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Persistence.Commun.Tests;

public class HorodatageChampsInterceptorTests
{
    private static ContexteDeTest CreerContexte()
    {
        var options = new DbContextOptionsBuilder<ContexteDeTest>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new HorodatageChampsInterceptor())
            .Options;
        return new ContexteDeTest(options);
    }

    [Fact]
    public async Task SaveChanges_horodate_les_champs_a_la_creation()
    {
        await using var contexte = CreerContexte();
        var entite = new EntiteDeTestPersistance("Valeur initiale");
        contexte.Entites.Add(entite);

        await contexte.SaveChangesAsync();

        var horodatages = entite.ObtenirHorodatagesChamps();
        Assert.True(horodatages.ContainsKey(nameof(EntiteDeTestPersistance.Nom)));
    }

    [Fact]
    public async Task SaveChanges_horodate_uniquement_le_champ_reellement_modifie()
    {
        await using var contexte = CreerContexte();
        var entite = new EntiteDeTestPersistance("Valeur initiale");
        contexte.Entites.Add(entite);
        await contexte.SaveChangesAsync();
        var horodatageInitial = entite.ObtenirHorodatagesChamps()[nameof(EntiteDeTestPersistance.Nom)];

        await Task.Delay(10);
        entite.DefinirNom("Valeur modifiée");
        await contexte.SaveChangesAsync();

        var horodatageApresModif = entite.ObtenirHorodatagesChamps()[nameof(EntiteDeTestPersistance.Nom)];
        Assert.True(horodatageApresModif > horodatageInitial);
    }

    [Fact]
    public async Task SaveChanges_ne_touche_pas_horodatages_si_rien_ne_change()
    {
        await using var contexte = CreerContexte();
        var entite = new EntiteDeTestPersistance("Valeur");
        contexte.Entites.Add(entite);
        await contexte.SaveChangesAsync();
        var horodatageInitial = entite.ObtenirHorodatagesChamps()[nameof(EntiteDeTestPersistance.Nom)];

        await Task.Delay(10);
        // Rien n'est modifié sur l'entité déjà suivie : EF la détecte comme
        // Unchanged (pas de forçage manuel de l'état, contrairement à une
        // version précédente de ce test — forcer State=Modified marque TOUTES
        // les propriétés comme modifiées côté EF Core, qu'elles aient changé ou
        // non, ce qui ne teste pas "rien ne change" mais "tout est marqué
        // changé de force").
        await contexte.SaveChangesAsync();

        var horodatageFinal = entite.ObtenirHorodatagesChamps()[nameof(EntiteDeTestPersistance.Nom)];
        Assert.Equal(horodatageInitial, horodatageFinal);
    }

    /// <summary>RAPPORT.md §83 : bug réel trouvé sur des données de production (un paiement
    /// enregistré, puis silencieusement effacé après une synchronisation). Avant ce correctif,
    /// une entité à l'état Added (ex. matérialisée par FusionChampsHelper.CreerEtAppliquer lors
    /// de l'application d'un changement reçu par synchronisation) voyait TOUS ses champs
    /// réhorodatés sans condition avec l'heure de TRAITEMENT locale/serveur, écrasant
    /// l'horodatage que FusionChampsHelper venait de poser l'instant d'avant — un horodatage
    /// qui représente le VRAI moment de la modification chez l'émetteur original, pas celui de
    /// ce traitement. ApplicationDistanteEnCours=true doit maintenant empêcher ça entièrement :
    /// l'horodatage posé juste avant la sauvegarde doit survivre tel quel.</summary>
    [Fact]
    public async Task SaveChanges_ne_reharodate_rien_quand_ApplicationDistanteEnCours_est_vrai()
    {
        await using var contexte = CreerContexte();
        var entite = new EntiteDeTestPersistance("Valeur initiale");
        contexte.Entites.Add(entite);

        // Simule FusionChampsHelper : pose un horodatage délibérément ANCIEN pour "Nom"
        // (représentant le vrai moment de la modification chez l'émetteur), AVANT la sauvegarde.
        var horodatageDelibere = DateTime.UtcNow.AddDays(-1);
        var horodatages = entite.ObtenirHorodatagesChamps();
        horodatages[nameof(EntiteDeTestPersistance.Nom)] = horodatageDelibere;
        entite.DefinirHorodatagesChamps(horodatages);

        contexte.ApplicationDistanteEnCours = true;
        await contexte.SaveChangesAsync();

        var horodatageApresSauvegarde = entite.ObtenirHorodatagesChamps()[nameof(EntiteDeTestPersistance.Nom)];
        Assert.Equal(horodatageDelibere, horodatageApresSauvegarde);
    }

    /// <summary>Contrepartie : une sauvegarde locale ORDINAIRE (ApplicationDistanteEnCours resté
    /// à sa valeur par défaut, faux) doit continuer à horodater normalement — le correctif ne
    /// doit désactiver l'horodatage QUE pendant l'application explicite d'un changement reçu.</summary>
    [Fact]
    public async Task SaveChanges_horodate_normalement_quand_ApplicationDistanteEnCours_est_faux()
    {
        await using var contexte = CreerContexte();
        Assert.False(contexte.ApplicationDistanteEnCours);
        var entite = new EntiteDeTestPersistance("Valeur initiale");
        contexte.Entites.Add(entite);

        await contexte.SaveChangesAsync();

        var horodatages = entite.ObtenirHorodatagesChamps();
        Assert.True(horodatages.ContainsKey(nameof(EntiteDeTestPersistance.Nom)));
    }
}
