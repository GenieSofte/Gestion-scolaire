using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Data.Tests;

public class LocalGrilleTarifaireRepositoryTests
{
    private static async Task<(GenieSoftLocalDbContext Contexte, string Chemin)> CreerContexteAsync()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"geniesoft-localgrilletarifaire-{Guid.NewGuid()}.db");
        var contexte = new GenieSoftLocalDbContext(GenieSoftLocalDbContext.CreerOptions(chemin));
        await contexte.Database.EnsureCreatedAsync(TestContext.Current.CancellationToken);
        return (contexte, chemin);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParIdAsync_retrouve_la_grille()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var repository = new LocalGrilleTarifaireRepository(contexte);
            var grille = new GrilleTarifaire(etablissementId, Guid.NewGuid(), Guid.NewGuid(), Secteur.Public, TypeEnseignement.General, 5000m);

            repository.Ajouter(grille);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouvee = await repository.ObtenirParIdAsync(grille.Id, etablissementId, TestContext.Current.CancellationToken);
            Assert.NotNull(trouvee);
            Assert.Equal(grille.Id, trouvee!.Id);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    [Fact]
    public async Task ObtenirToutesAsync_filtre_par_etablissement()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementA = Guid.NewGuid();
            var etablissementB = Guid.NewGuid();
            var repository = new LocalGrilleTarifaireRepository(contexte);
            repository.Ajouter(new GrilleTarifaire(etablissementA, Guid.NewGuid(), Guid.NewGuid(), Secteur.Public, TypeEnseignement.General, 5000m));
            repository.Ajouter(new GrilleTarifaire(etablissementB, Guid.NewGuid(), Guid.NewGuid(), Secteur.Public, TypeEnseignement.General, 5000m));
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var resultat = await repository.ObtenirToutesAsync(etablissementA, TestContext.Current.CancellationToken);
            Assert.Single(resultat);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    /// <summary>Utile pour éviter les doublons à la création (même rôle que côté serveur,
    /// EfGrilleTarifaireRepository.ObtenirParCombinaisonAsync) : la combinaison type de
    /// frais × période × secteur × type d'enseignement définit l'identité d'une grille.</summary>
    [Fact]
    public async Task ObtenirParCombinaisonAsync_retrouve_la_grille_correspondante_et_ignore_les_autres_combinaisons()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var typeFraisId = Guid.NewGuid();
            var periodeFraisId = Guid.NewGuid();
            var repository = new LocalGrilleTarifaireRepository(contexte);
            var grille = new GrilleTarifaire(etablissementId, typeFraisId, periodeFraisId, Secteur.Prive, TypeEnseignement.Professionnel, 12000m);
            repository.Ajouter(grille);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouvee = await repository.ObtenirParCombinaisonAsync(
                etablissementId, typeFraisId, periodeFraisId, Secteur.Prive, TypeEnseignement.Professionnel, null, TestContext.Current.CancellationToken);
            Assert.NotNull(trouvee);
            Assert.Equal(grille.Id, trouvee!.Id);

            var autreSecteur = await repository.ObtenirParCombinaisonAsync(
                etablissementId, typeFraisId, periodeFraisId, Secteur.Public, TypeEnseignement.Professionnel, null, TestContext.Current.CancellationToken);
            Assert.Null(autreSecteur);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }

    /// <summary>RAPPORT.md §74 : une grille générique (niveau=null) et une grille spécifique à
    /// un niveau peuvent coexister pour la même combinaison type de frais × période × secteur ×
    /// type d'enseignement — ObtenirParCombinaisonAsync doit distinguer les deux.</summary>
    [Fact]
    public async Task ObtenirParCombinaisonAsync_distingue_la_grille_generique_de_la_grille_specifique_a_un_niveau()
    {
        var (contexte, chemin) = await CreerContexteAsync();
        try
        {
            var etablissementId = Guid.NewGuid();
            var typeFraisId = Guid.NewGuid();
            var periodeFraisId = Guid.NewGuid();
            var niveauClasseId = Guid.NewGuid();
            var repository = new LocalGrilleTarifaireRepository(contexte);

            var generique = new GrilleTarifaire(etablissementId, typeFraisId, periodeFraisId, Secteur.Prive, TypeEnseignement.General, 90000m);
            var specifique = new GrilleTarifaire(etablissementId, typeFraisId, periodeFraisId, Secteur.Prive, TypeEnseignement.General, 150000m, niveauClasseId);
            repository.Ajouter(generique);
            repository.Ajouter(specifique);
            await contexte.SaveChangesAsync(TestContext.Current.CancellationToken);

            var trouveeGenerique = await repository.ObtenirParCombinaisonAsync(
                etablissementId, typeFraisId, periodeFraisId, Secteur.Prive, TypeEnseignement.General, null, TestContext.Current.CancellationToken);
            var trouveeSpecifique = await repository.ObtenirParCombinaisonAsync(
                etablissementId, typeFraisId, periodeFraisId, Secteur.Prive, TypeEnseignement.General, niveauClasseId, TestContext.Current.CancellationToken);

            Assert.Equal(generique.Id, trouveeGenerique!.Id);
            Assert.Equal(specifique.Id, trouveeSpecifique!.Id);
            Assert.Equal(90000m, trouveeGenerique.Montant);
            Assert.Equal(150000m, trouveeSpecifique.Montant);
        }
        finally
        {
            await contexte.DisposeAsync();
            File.Delete(chemin);
        }
    }
}
