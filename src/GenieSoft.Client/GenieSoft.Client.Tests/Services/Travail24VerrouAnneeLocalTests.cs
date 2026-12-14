using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Travail 24d, sur le poste hors ligne : le statut de l'année est respecté avant d'écrire, avec le message du serveur.</summary>
[Collection("État applicatif statique séquentiel")]
public class Travail24VerrouAnneeLocalTests
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    /// <summary>Une école avec une année en cours, et une seconde année dans l'état voulu (posé comme s'il venait du serveur).</summary>
    private static async Task<(Guid Etab, Classe Classe, PeriodeNotation Periode)> PreparerAsync(StatutAnneeScolaire statutCible)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        contexte.ApplicationDistanteEnCours = true;
        var etab = Guid.NewGuid();
        var jour = DateTime.UtcNow.Date;
        var enCours = new AnneeScolaire(etab, "En cours", jour.AddMonths(-2), jour.AddMonths(8));
        // RAPPORT §218 : le statut se calcule à partir des dates — après l'année en cours : en préparation ; avant : clôturée.
        var decalage = statutCible == StatutAnneeScolaire.Cloturee ? -24 : 0;
        var cible = new AnneeScolaire(etab, "Cible", jour.AddMonths(10 + decalage), jour.AddMonths(20 + decalage));
        var niveau = new NiveauClasse(etab, "6e", Cycle.College);
        var classe = new Classe(etab, "6e A", niveau.Id, cible.Id, Cycle.College, TypeEnseignement.General);
        var periode = new PeriodeNotation(etab, cible.Id, "T1", jour.AddMonths(10), jour.AddMonths(13));
        contexte.AddRange(enCours, cible, niveau, classe, periode);
        await contexte.SaveChangesAsync(Ct);
        return (etab, classe, periode);
    }

    private static Evaluation NouvelleEvaluation(Guid etab, Classe classe, PeriodeNotation periode) =>
        new(etab, periode.Id, classe.Id, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Devoir 1", DateTime.UtcNow.Date);

    [Fact]
    public async Task Hors_ligne_une_evaluation_dans_une_annee_en_preparation_est_refusee()
    {
        var (etab, classe, periode) = await PreparerAsync(StatutAnneeScolaire.EnPreparation);
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        contexte.Add(NouvelleEvaluation(etab, classe, periode));

        var ex = await Assert.ThrowsAsync<DomainException>(() => contexte.SaveChangesAsync(Ct));
        Assert.Equal(ReglesStatutAnnee.MessageEnPreparation, ex.Message);
    }

    [Fact]
    public async Task Hors_ligne_une_classe_se_prepare_dans_une_annee_en_preparation()
    {
        var (etab, classe, _) = await PreparerAsync(StatutAnneeScolaire.EnPreparation);
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        contexte.Add(new Classe(etab, "6e B", classe.NiveauClasseId, classe.AnneeScolaireId, Cycle.College, TypeEnseignement.General));

        await contexte.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task Hors_ligne_rien_ne_s_ajoute_dans_une_annee_cloturee()
    {
        var (etab, classe, _) = await PreparerAsync(StatutAnneeScolaire.Cloturee);
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        contexte.Add(new Classe(etab, "6e B", classe.NiveauClasseId, classe.AnneeScolaireId, Cycle.College, TypeEnseignement.General));

        var ex = await Assert.ThrowsAsync<DomainException>(() => contexte.SaveChangesAsync(Ct));
        Assert.Equal(AnneeScolaire.MessageAnneeCloturee, ex.Message);
    }
}
