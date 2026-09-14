using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Infrastructure.Persistence.Configurations;
using GenieSoft.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Infrastructure.Tests;

[Collection("PostgreSql")]
public class EfSynthesePeriodeEleveRepositoryTests
{
    private readonly PostgreSqlFixture _fixture;

    public EfSynthesePeriodeEleveRepositoryTests(PostgreSqlFixture fixture) => _fixture = fixture;

    private async Task<(Guid etablissementId, Guid eleveId, Guid classeId, Guid periodeId)> CreerDependancesAsync()
    {
        await using var contexte = _fixture.CreerContexte();
        var etablissement = new Etablissement(PaysConfiguration.IdNiger, "École de test", Secteur.Public);
        var statutEleve = new StatutEleve("INSCRIT", "Inscrit", systeme: true, etablissementId: null);
        var eleve = new Eleve(etablissement.Id, "MAT-001", "Fatima", "Souley", new DateTime(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc), statutEleve.Id);
        var niveauClasse = new NiveauClasse(etablissement.Id, "6e", Cycle.College);
        var anneeScolaire = new AnneeScolaire(etablissement.Id, "2025-2026", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc));
        var classe = new Classe(etablissement.Id, "6e A", niveauClasse.Id, anneeScolaire.Id, Cycle.College, TypeEnseignement.General);
        var periode = new PeriodeNotation(etablissement.Id, anneeScolaire.Id, "Trimestre 1", new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 12, 1, 0, 0, 0, DateTimeKind.Utc));

        contexte.Etablissements.Add(etablissement);
        contexte.StatutsEleves.Add(statutEleve);
        contexte.Eleves.Add(eleve);
        contexte.NiveauxClasses.Add(niveauClasse);
        contexte.AnneesScolaires.Add(anneeScolaire);
        contexte.Classes.Add(classe);
        contexte.PeriodesNotation.Add(periode);
        await contexte.SaveChangesAsync();

        return (etablissement.Id, eleve.Id, classe.Id, periode.Id);
    }

    [Fact]
    public async Task Ajouter_puis_relecture_conserve_le_json_des_moyennes_par_matiere()
    {
        var (etablissementId, eleveId, classeId, periodeId) = await CreerDependancesAsync();
        // Note : Postgres normalise la représentation texte des colonnes jsonb (espace après ":"),
        // donc le littéral doit déjà être dans la forme canonique pour que le round-trip soit un match exact.
        var moyennesJson = "{\"" + Guid.NewGuid() + "\": 14.5}";
        Guid syntheseId;

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfSynthesePeriodeEleveRepository(contexte);
            var synthese = new SynthesePeriodeEleve(etablissementId, eleveId, periodeId, classeId, moyennesJson, 14.5m, 1, 1);
            syntheseId = synthese.Id;
            depot.Ajouter(synthese);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var relue = await contexte.SynthesesPeriodeEleve.SingleAsync(s => s.Id == syntheseId);
            Assert.Equal(moyennesJson, relue.MoyennesMatieres);
            Assert.Equal(14.5m, relue.MoyenneGenerale);
        }
    }

    [Fact]
    public async Task Supprimer_retire_la_synthese_de_la_base()
    {
        var (etablissementId, eleveId, classeId, periodeId) = await CreerDependancesAsync();
        Guid syntheseId;

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfSynthesePeriodeEleveRepository(contexte);
            var synthese = new SynthesePeriodeEleve(etablissementId, eleveId, periodeId, classeId, "{}", null, null, 1);
            syntheseId = synthese.Id;
            depot.Ajouter(synthese);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var depot = new EfSynthesePeriodeEleveRepository(contexte);
            var synthese = await contexte.SynthesesPeriodeEleve.SingleAsync(s => s.Id == syntheseId);
            depot.Supprimer(synthese);
            await contexte.SaveChangesAsync();
        }

        await using (var contexte = _fixture.CreerContexte())
        {
            var existeEncore = await contexte.SynthesesPeriodeEleve.AnyAsync(s => s.Id == syntheseId);
            Assert.False(existeEncore);
        }
    }
}
