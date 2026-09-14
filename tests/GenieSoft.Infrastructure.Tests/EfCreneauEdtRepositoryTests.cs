using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfCreneauEdtRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfCreneauEdtRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid classeId, Guid matiereId, Guid enseignantId, Guid anneeScolaireId)> CreerPrerequisAsync(string suffixe)
    {
        await using var contexte = _fixture.CreerContexte();

        var etablissement = new Etablissement(PaysConfiguration.IdNiger, $"École de test EDT {suffixe}", Secteur.Public);
        contexte.Etablissements.Add(etablissement);

        var niveauClasse = new NiveauClasse(etablissement.Id, "6ème", Cycle.College);
        contexte.NiveauxClasses.Add(niveauClasse);

        var anneeScolaire = new AnneeScolaire(
            etablissement.Id, "2026-2027",
            new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc));
        contexte.AnneesScolaires.Add(anneeScolaire);

        var classe = new Classe(etablissement.Id, "6ème A", niveauClasse.Id, anneeScolaire.Id, Cycle.College, TypeEnseignement.General);
        contexte.Classes.Add(classe);

        var matiere = new Matiere(etablissement.Id, "Histoire-Géographie");
        contexte.Matieres.Add(matiere);

        var statutEnseignant = new StatutEnseignant("TIT", "Titulaire", systeme: false, etablissement.Id);
        contexte.StatutsEnseignants.Add(statutEnseignant);

        var enseignant = new Enseignant(etablissement.Id, "Boubacar", "Hassane", statutEnseignant.Id);
        contexte.Enseignants.Add(enseignant);

        await contexte.SaveChangesAsync();
        return (etablissement.Id, classe.Id, matiere.Id, enseignant.Id, anneeScolaire.Id);
    }

    [Fact]
    public async Task Ajouter_puis_ObtenirParIdAsync_retrouve_le_creneau_dans_le_meme_etablissement()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = await CreerPrerequisAsync("1");

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfCreneauEdtRepository(contexte);
            depot.Ajouter(new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId,
                1, TimeSpan.FromHours(8), TimeSpan.FromHours(9), "Salle 3"));
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfCreneauEdtRepository(contexte);
            var creneaux = await depot.ObtenirTousAsync(etablissementId, CancellationToken.None);

            var creneau = Assert.Single(creneaux);
            Assert.Equal("Salle 3", creneau.Salle);

            var trouve = await depot.ObtenirParIdAsync(creneau.Id, etablissementId, CancellationToken.None);
            Assert.NotNull(trouve);
        }
    }

    [Fact]
    public async Task ObtenirParIdAsync_retourne_null_pour_un_autre_etablissement()
    {
        var (etablissementId, classeId, matiereId, enseignantId, anneeScolaireId) = await CreerPrerequisAsync("2");
        var (autreEtablissementId, _, _, _, _) = await CreerPrerequisAsync("3");

        Guid creneauId;
        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfCreneauEdtRepository(contexte);
            var creneau = new CreneauEdt(etablissementId, classeId, matiereId, enseignantId, anneeScolaireId, 1, TimeSpan.FromHours(8), TimeSpan.FromHours(9));
            depot.Ajouter(creneau);
            await contexte.SaveChangesAsync();
            creneauId = creneau.Id;
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfCreneauEdtRepository(contexte);
            var trouve = await depot.ObtenirParIdAsync(creneauId, autreEtablissementId, CancellationToken.None);
            Assert.Null(trouve);
        }
    }

}
