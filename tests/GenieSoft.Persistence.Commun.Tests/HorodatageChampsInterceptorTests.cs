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
}
