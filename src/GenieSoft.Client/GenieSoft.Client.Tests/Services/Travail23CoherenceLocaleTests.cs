using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Travail 23, sur le poste hors ligne : une combinaison incompatible est refusée avant d'écrire, sans attendre le serveur.</summary>
[Collection("État applicatif statique séquentiel")]
public class Travail23CoherenceLocaleTests
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private sealed record Poste(Guid Annee, Guid AutreAnnee, Classe Classe, Matiere Maths, Enseignant Awa);

    private static async Task<Poste> PreparerAsync(bool affectee, bool aLaMatiere)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etab = Guid.NewGuid();
        var aujourdHui = DateTime.UtcNow.Date;
        var annee = new AnneeScolaire(etab, "En cours", aujourdHui.AddMonths(-2), aujourdHui.AddMonths(8));
        var autre = new AnneeScolaire(etab, "Suivante", aujourdHui.AddMonths(10), aujourdHui.AddMonths(20));
        var niveau = new NiveauClasse(etab, "6e", Cycle.College);
        var classe = new Classe(etab, "6e A", niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General);
        var maths = new Matiere(etab, "Mathématiques");
        var awa = new Enseignant(etab, "Awa", "Diallo", Guid.NewGuid());
        contexte.AddRange(annee, autre, niveau, classe, maths, awa);
        if (aLaMatiere) contexte.Add(new EnseignantMatiere(etab, awa.Id, maths.Id));
        if (affectee) contexte.Add(new AffectationEnseignant(etab, awa.Id, classe.Id, maths.Id, annee.Id, null, null, false));
        await contexte.SaveChangesAsync(Ct);
        return new Poste(annee.Id, autre.Id, classe, maths, awa);
    }

    [Fact]
    public async Task Hors_ligne_un_creneau_sans_affectation_est_refuse_avec_un_message_clair()
    {
        var p = await PreparerAsync(affectee: false, aLaMatiere: true);
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();

        var ex = await Assert.ThrowsAsync<DomainException>(() => CoherenceLocale.VerifierCreneauAsync(contexte, p.Classe.Id, p.Maths.Id, p.Awa.Id, p.Annee, Ct));
        Assert.Equal("Awa Diallo n'est pas affecté à « Mathématiques » dans la classe « 6e A ». Faites d'abord l'affectation dans la fiche de la classe.", ex.Message);
    }

    [Fact]
    public async Task Hors_ligne_un_creneau_affecte_passe()
    {
        var p = await PreparerAsync(affectee: true, aLaMatiere: true);
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();

        await CoherenceLocale.VerifierCreneauAsync(contexte, p.Classe.Id, p.Maths.Id, p.Awa.Id, p.Annee, Ct);
    }

    [Fact]
    public async Task Hors_ligne_une_affectation_sans_la_matiere_dans_la_fiche_est_refusee()
    {
        var p = await PreparerAsync(affectee: false, aLaMatiere: false);
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();

        var ex = await Assert.ThrowsAsync<DomainException>(() => CoherenceLocale.VerifierAffectationAsync(contexte, p.Awa.Id, p.Classe.Id, p.Maths.Id, p.Annee, Ct));
        Assert.Contains("Awa Diallo n'enseigne pas « Mathématiques »", ex.Message);
    }

    [Fact]
    public async Task Hors_ligne_une_inscription_dans_une_classe_d_une_autre_annee_est_refusee()
    {
        var p = await PreparerAsync(affectee: false, aLaMatiere: false);
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();

        await CoherenceLocale.VerifierInscriptionAsync(contexte, p.Classe.Id, p.Annee, Ct);
        var ex = await Assert.ThrowsAsync<DomainException>(() => CoherenceLocale.VerifierInscriptionAsync(contexte, p.Classe.Id, p.AutreAnnee, Ct));
        Assert.Contains("n'appartient pas à l'année scolaire de l'inscription", ex.Message);
    }
}
