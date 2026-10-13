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
    /// ce traitement. Lister explicitement l'entité dans EntitesSynchroniseesEnCours doit
    /// maintenant empêcher ça entièrement : l'horodatage posé juste avant la sauvegarde doit
    /// survivre tel quel.</summary>
    [Fact]
    public async Task SaveChanges_ne_reharodate_rien_pour_une_entite_listee_dans_EntitesSynchroniseesEnCours()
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

        contexte.EntitesSynchroniseesEnCours.Add(entite);
        await contexte.SaveChangesAsync();

        var horodatageApresSauvegarde = entite.ObtenirHorodatagesChamps()[nameof(EntiteDeTestPersistance.Nom)];
        Assert.Equal(horodatageDelibere, horodatageApresSauvegarde);
    }

    /// <summary>Contrepartie : une sauvegarde locale ORDINAIRE (aucune entité listée dans
    /// EntitesSynchroniseesEnCours) doit continuer à horodater normalement — le correctif ne
    /// doit désactiver l'horodatage QUE pour les entités explicitement listées.</summary>
    [Fact]
    public async Task SaveChanges_horodate_normalement_une_entite_absente_de_EntitesSynchroniseesEnCours()
    {
        await using var contexte = CreerContexte();
        Assert.Empty(contexte.EntitesSynchroniseesEnCours);
        var entite = new EntiteDeTestPersistance("Valeur initiale");
        contexte.Entites.Add(entite);

        await contexte.SaveChangesAsync();

        var horodatages = entite.ObtenirHorodatagesChamps();
        Assert.True(horodatages.ContainsKey(nameof(EntiteDeTestPersistance.Nom)));
    }

    /// <summary>RAPPORT.md §83 (régression trouvée par revue indépendante, corrigée) : la
    /// première version de ce correctif utilisait un drapeau booléen global à TOUTE la
    /// sauvegarde — ce qui privait aussi de tout horodatage une AUTRE entité ajoutée en effet
    /// de bord dans la MÊME sauvegarde (ex. un JournalAudit créé par
    /// AjouterAuditPaiementOuRecuPousse pendant qu'un paiement poussé est fusionné). Ce test
    /// prouve que le mécanisme actuel, précis par entité, ne reproduit pas cette régression :
    /// une entité listée dans EntitesSynchroniseesEnCours garde son horodatage délibéré, tandis
    /// qu'une AUTRE entité ajoutée dans la même sauvegarde, jamais listée, est horodatée
    /// normalement.</summary>
    [Fact]
    public async Task SaveChanges_horodate_normalement_une_deuxieme_entite_non_listee_de_la_meme_sauvegarde()
    {
        await using var contexte = CreerContexte();
        var entiteSynchronisee = new EntiteDeTestPersistance("Venue de la fusion");
        var entiteOrdinaire = new EntiteDeTestPersistance("Effet de bord local");
        contexte.Entites.Add(entiteSynchronisee);
        contexte.Entites.Add(entiteOrdinaire);

        var horodatageDelibere = DateTime.UtcNow.AddDays(-1);
        var horodatages = entiteSynchronisee.ObtenirHorodatagesChamps();
        horodatages[nameof(EntiteDeTestPersistance.Nom)] = horodatageDelibere;
        entiteSynchronisee.DefinirHorodatagesChamps(horodatages);

        contexte.EntitesSynchroniseesEnCours.Add(entiteSynchronisee);
        await contexte.SaveChangesAsync();

        Assert.Equal(
            horodatageDelibere,
            entiteSynchronisee.ObtenirHorodatagesChamps()[nameof(EntiteDeTestPersistance.Nom)]);
        Assert.True(entiteOrdinaire.ObtenirHorodatagesChamps().ContainsKey(nameof(EntiteDeTestPersistance.Nom)));
        Assert.NotEqual(
            horodatageDelibere,
            entiteOrdinaire.ObtenirHorodatagesChamps()[nameof(EntiteDeTestPersistance.Nom)]);
    }
}
