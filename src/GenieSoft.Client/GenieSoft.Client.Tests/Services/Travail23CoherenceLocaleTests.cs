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

    [Fact]
    public async Task Hors_ligne_une_classe_dans_un_autre_cycle_que_son_niveau_est_refusee()
    {
        var niveau = new NiveauClasse(Guid.NewGuid(), "3e", Cycle.College);
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        contexte.Add(niveau);
        await contexte.SaveChangesAsync(Ct);

        await CoherenceLocale.VerifierClasseAsync(contexte, niveau.Id, Cycle.College, Ct);
        var ex = await Assert.ThrowsAsync<DomainException>(() => CoherenceLocale.VerifierClasseAsync(contexte, niveau.Id, Cycle.Primaire, Ct));
        Assert.Equal("Le niveau « 3e » appartient au cycle Collège : la classe doit être dans ce cycle, pas dans le cycle Primaire.", ex.Message);
    }

    [Fact]
    public async Task Hors_ligne_preparer_l_annee_suivante_refuse_une_classe_dans_un_autre_cycle_que_son_niveau_sans_rien_ecrire()
    {
        var etab = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etab);
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", [CodesPermission.AnneeScolaireCreer]);
        try
        {
            var annee = new AnneeScolaire(etab, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 15));
            var troisieme = new NiveauClasse(etab, "3 ème", Cycle.College);
            await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
            {
                contexte.AddRange(annee, troisieme,
                    new Classe(etab, "3ème A", troisieme.Id, annee.Id, Cycle.College, TypeEnseignement.General),
                    new Classe(etab, "3ème B", troisieme.Id, annee.Id, Cycle.Primaire, TypeEnseignement.General));
                await contexte.SaveChangesAsync(Ct);
            }

            var ex = await Assert.ThrowsAsync<DomainException>(() => new ServicePassageAnneeLocal()
                .PreparerAsync(annee.Id, "2027-2028", new DateTime(2027, 9, 1), new DateTime(2028, 7, 15), Ct));

            Assert.Equal("Classe(s) dans un autre cycle que leur niveau : « 3ème B ». Corrigez leur cycle (Classes › Modifier), puis préparez l'année suivante.", ex.Message);
            await using var verif = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            Assert.Single(verif.AnneesScolaires.Where(a => a.EtablissementId == etab));
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        }
    }

    [Fact]
    public async Task Hors_ligne_un_nom_de_classe_deja_pris_dans_l_annee_est_refuse_a_la_creation_au_renommage_et_a_la_reactivation()
    {
        var etab = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etab);
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", [CodesPermission.ClasseCreer, CodesPermission.ClasseModifier, CodesPermission.ClasseArchiver]);
        try
        {
            var annee = new AnneeScolaire(etab, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 15));
            var troisieme = new NiveauClasse(etab, "3 ème", Cycle.College);
            var troisiemeA = new Classe(etab, "3ème A", troisieme.Id, annee.Id, Cycle.College, TypeEnseignement.General);
            var troisiemeC = new Classe(etab, "3ème C", troisieme.Id, annee.Id, Cycle.College, TypeEnseignement.General);
            var archivee = new Classe(etab, "3e B", troisieme.Id, annee.Id, Cycle.College, TypeEnseignement.General);
            archivee.MarquerSupprime(null, DateTime.UtcNow);
            await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
            {
                contexte.AddRange(annee, troisieme, troisiemeA, troisiemeC, archivee);
                await contexte.SaveChangesAsync(Ct);
            }
            var service = new ServiceClassesLocal();
            CreerClasseApiRequest Nouvelle(string nom) => new(nom, troisieme.Id, annee.Id, CycleApi.College, TypeEnseignementApi.General, null, null, null);

            var ex = await Assert.ThrowsAsync<DomainException>(() => service.CreerClasseAsync(Nouvelle("3e A"), Ct));
            Assert.Equal("Une classe « 3ème A » existe déjà dans cette année scolaire : « 3e A » est le même nom écrit autrement, et deux classes ne peuvent pas porter le même nom.", ex.Message);

            ex = await Assert.ThrowsAsync<DomainException>(() => service.ModifierClasseAsync(troisiemeC.Id, new ModifierClasseApiRequest("3 ème A", CycleApi.College, null, null), Ct));
            Assert.Equal("Une classe « 3ème A » existe déjà dans cette année scolaire : deux classes ne peuvent pas porter le même nom.", ex.Message);

            // L'archivée « 3e B » ne bloque pas « 3ème B » ; mais elle ne peut plus revenir à côté.
            await service.CreerClasseAsync(Nouvelle("3ème B"), Ct);
            ex = await Assert.ThrowsAsync<DomainException>(() => service.ReactiverClasseAsync(archivee.Id, Ct));
            Assert.Equal("Une classe « 3ème B » existe déjà dans cette année scolaire : « 3e B » est le même nom écrit autrement, et deux classes ne peuvent pas porter le même nom.", ex.Message);

            await using var verif = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            var actives = verif.Classes.Where(c => c.AnneeScolaireId == annee.Id && !c.EstSupprime).AsEnumerable().Select(c => c.Nom).Order();
            Assert.Equal(["3ème A", "3ème B", "3ème C"], actives);
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        }
    }

    [Fact]
    public async Task Hors_ligne_deux_anciennes_classes_en_double_restent_modifiables_mais_bloquent_preparer_l_annee_suivante_sans_rien_ecrire()
    {
        var etab = Guid.NewGuid();
        ConfigurationClientDeTest.DefinirEtablissement(etab);
        SessionUtilisateur.Ouvrir(null, Guid.NewGuid(), "Test", [CodesPermission.ClasseModifier, CodesPermission.AnneeScolaireCreer]);
        try
        {
            var annee = new AnneeScolaire(etab, "2026-2027", new DateTime(2026, 9, 1), new DateTime(2027, 7, 15));
            var troisieme = new NiveauClasse(etab, "3 ème", Cycle.College);
            var premiere = new Classe(etab, "3ème A", troisieme.Id, annee.Id, Cycle.College, TypeEnseignement.General);
            var seconde = new Classe(etab, "3e A", troisieme.Id, annee.Id, Cycle.College, TypeEnseignement.General);
            await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
            {
                contexte.AddRange(annee, troisieme, premiere, seconde);
                await contexte.SaveChangesAsync(Ct);
            }

            await new ServiceClassesLocal().ModifierClasseAsync(seconde.Id, new ModifierClasseApiRequest("3e A", CycleApi.College, 45, "Salle 12"), Ct);

            var ex = await Assert.ThrowsAsync<DomainException>(() => new ServicePassageAnneeLocal()
                .PreparerAsync(annee.Id, "2027-2028", new DateTime(2027, 9, 1), new DateTime(2028, 7, 15), Ct));
            Assert.StartsWith("Plusieurs classes portent le même nom : ", ex.Message);
            Assert.Contains("« 3ème A »", ex.Message);
            Assert.Contains("« 3e A »", ex.Message);
            Assert.EndsWith("Renommez ou archivez l'une d'elles (Classes), puis préparez l'année suivante.", ex.Message);

            await using var verif = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
            Assert.Equal(45, verif.Classes.Single(c => c.Id == seconde.Id).Capacite);
            Assert.Single(verif.AnneesScolaires.Where(a => a.EtablissementId == etab));
        }
        finally
        {
            SessionUtilisateur.Fermer();
            ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid());
        }
    }
}
