using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Le registre des cartes scolaires sur le poste (RAPPORT.md §127.6-D, lot 2) : émission hors ligne, numéro et rang, une seule carte
/// valable par année, remplacement (l'ancienne part avant la nouvelle vers le serveur), carte perdue, réimpression consignée, droits.
/// Utilise la base locale de test.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceCartesScolairesLocalTests : IDisposable
{
    public ServiceCartesScolairesLocalTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private sealed record Eleve(Guid EtablissementId, Guid EleveId, Guid InscriptionId, Guid AnneeId);

    /// <summary>Un vrai élève inscrit pour 2026-2027 dans la base locale de test (les clés étrangères de la carte l'exigent), et la session d'un
    /// utilisateur qui a les droits donnés.</summary>
    private static Task<Eleve> PreparerAsync(params string[] permissions) => PreparerAsync("CSB-0142", avecCle: false, permissions);

    private static async Task<Eleve> PreparerAsync(string? matricule, bool avecCle, string[] permissions)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Secteur.Prive);
        if (avecCle) etablissement.AttribuerCleVerificationCarte(DateTime.UtcNow);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Moussa Garba");
        var statut = new StatutEleve($"INSCRIT-{Guid.NewGuid():N}"[..20], "Inscrit", systeme: true, etablissementId: null);
        var eleve = new GenieSoft.Domain.Entities.Eleve(etablissement.Id, matricule, "Aïchatou", "Mahamadou Ibrahim",
            new DateTime(2011, 3, 14, 0, 0, 0, DateTimeKind.Utc), statut.Id);
        var niveau = new NiveauClasse(etablissement.Id, "4e", Cycle.College);
        var annee = new AnneeScolaire(etablissement.Id, "2026-2027", new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2027, 7, 1, 0, 0, 0, DateTimeKind.Utc));
        var classe = new Classe(etablissement.Id, "4e B", niveau.Id, annee.Id, Cycle.College, TypeEnseignement.General);
        var inscription = new Inscription(etablissement.Id, eleve.Id, annee.Id, classe.Id, TypeInscription.Nouvelle);
        contexte.Etablissements.Add(etablissement);
        contexte.Utilisateurs.Add(utilisateur);
        contexte.Add(statut);
        contexte.Add(eleve);
        contexte.Add(niveau);
        contexte.Add(annee);
        contexte.Add(classe);
        contexte.Add(inscription);
        await contexte.SaveChangesAsync(ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Moussa Garba", permissions);
        return new Eleve(etablissement.Id, eleve.Id, inscription.Id, annee.Id);
    }

    private static Task<CarteScolaireLigne> EmettreAsync(ServiceCartesScolairesLocal service, Eleve e) =>
        service.EmettreAsync(e.EleveId, e.InscriptionId, e.AnneeId, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Sans_le_droit_d_etablir_une_carte_rien_n_est_ecrit()
    {
        var e = await PreparerAsync("eleve.consulter");
        var service = new ServiceCartesScolairesLocal();

        var erreur = await Assert.ThrowsAsync<DomainException>(() => EmettreAsync(service, e));

        Assert.Equal("Vous n'avez pas le droit d'établir une carte scolaire. Demandez à un administrateur de le faire.", erreur.Message);
        Assert.Empty(await service.ObtenirCartesEleveAsync(e.EleveId, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task La_premiere_carte_porte_le_matricule_l_annee_et_le_rang_1_et_son_emetteur()
    {
        var e = await PreparerAsync(CodesPermission.CarteScolaireEmettre);
        var service = new ServiceCartesScolairesLocal();

        var carte = await EmettreAsync(service, e);

        Assert.Equal("CSB-0142-26-1", carte.Numero);
        Assert.True(CodeVerificationCarte.EstCode(carte.Code!, CodeVerificationCarte.LongueurCode)); // sans clé : tiré au hasard
        Assert.Equal(StatutCarteScolaire.Valable, carte.Statut);
        Assert.Equal("Moussa Garba", carte.EmisePar);
        Assert.Equal(carte, Assert.Single(await service.ObtenirCartesEleveAsync(e.EleveId, TestContext.Current.CancellationToken)));
    }

    /// <summary>§231 : sans matricule, la carte s'établit ; son numéro est son code court, tiré de la clé de l'école comme dans l'aperçu, et le code
    /// part au serveur avec la carte. Un remplacement donne un nouveau code.</summary>
    [Fact]
    public async Task Sans_matricule_la_carte_a_pour_numero_le_code_tire_de_la_cle_de_l_ecole()
    {
        var ct = TestContext.Current.CancellationToken;
        var e = await PreparerAsync(null, avecCle: true, [CodesPermission.CarteScolaireEmettre, CodesPermission.CarteScolaireRemplacer]);
        var service = new ServiceCartesScolairesLocal();

        var carte = await EmettreAsync(service, e);
        var nouvelle = await service.RemplacerAsync(carte.Id, "Carte perdue", ct);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var cle = (await contexte.Etablissements.AsNoTracking().SingleAsync(x => x.Id == e.EtablissementId, ct)).CleVerificationCarte!;
        Assert.Equal(CodeVerificationCarte.CodeCarte(cle, e.EleveId, e.AnneeId, 1), carte.Code);
        Assert.Equal(carte.Code, carte.Numero);
        Assert.Equal(CodeVerificationCarte.CodeCarte(cle, e.EleveId, e.AnneeId, 2), nouvelle.Code);
        var creation = await contexte.ChangementsSortants.AsNoTracking()
            .SingleAsync(c => c.EnregistrementId == carte.Id && c.TypeOperation == "Creation", ct);
        Assert.Contains($"\"{carte.Code}\"", creation.ChampsJson);
    }

    [Fact]
    public async Task Etablir_a_nouveau_rend_la_carte_valable_existante_sans_en_creer_une_autre()
    {
        var e = await PreparerAsync(CodesPermission.CarteScolaireEmettre);
        var service = new ServiceCartesScolairesLocal();

        var premiere = await EmettreAsync(service, e);
        var seconde = await EmettreAsync(service, e);

        Assert.Equal(premiere.Id, seconde.Id);
        Assert.Single(await service.ObtenirCartesEleveAsync(e.EleveId, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Remplacer_une_carte_l_invalide_et_en_etablit_une_au_rang_suivant_envoyee_apres_l_ancienne()
    {
        var e = await PreparerAsync(CodesPermission.CarteScolaireEmettre, CodesPermission.CarteScolaireRemplacer);
        var service = new ServiceCartesScolairesLocal();
        var ancienne = await EmettreAsync(service, e);

        var nouvelle = await service.RemplacerAsync(ancienne.Id, "Carte abîmée", TestContext.Current.CancellationToken);

        Assert.Equal("CSB-0142-26-2", nouvelle.Numero);
        var cartes = await service.ObtenirCartesEleveAsync(e.EleveId, TestContext.Current.CancellationToken);
        var remplacee = cartes.Single(c => c.Id == ancienne.Id);
        Assert.Equal(StatutCarteScolaire.Remplacee, remplacee.Statut);
        Assert.Equal("Carte abîmée", remplacee.MotifFinValidite);
        Assert.Equal(nouvelle.Id, cartes.Single(c => c.Statut == StatutCarteScolaire.Valable).Id);

        // Le serveur refuse une seconde carte valable : la fin de validité de l'ancienne doit partir AVANT la nouvelle carte.
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var envois = await contexte.ChangementsSortants.AsNoTracking().Where(c => c.NomTable == "cartescolaire")
            .OrderBy(c => c.DateEnregistrement).ToListAsync(TestContext.Current.CancellationToken);
        var finAncienne = envois.Single(c => c.EnregistrementId == ancienne.Id && c.TypeOperation == "Modification");
        var creationNouvelle = envois.Single(c => c.EnregistrementId == nouvelle.Id);
        Assert.True(finAncienne.DateEnregistrement < creationNouvelle.DateEnregistrement);
    }

    [Fact]
    public async Task Remplacer_sans_motif_est_refuse_et_l_ancienne_carte_reste_valable()
    {
        var e = await PreparerAsync(CodesPermission.CarteScolaireEmettre, CodesPermission.CarteScolaireRemplacer);
        var service = new ServiceCartesScolairesLocal();
        var carte = await EmettreAsync(service, e);

        var erreur = await Assert.ThrowsAsync<DomainException>(() => service.RemplacerAsync(carte.Id, "  ", TestContext.Current.CancellationToken));

        Assert.Equal("Indiquez le motif du remplacement.", erreur.Message);
        Assert.Equal(StatutCarteScolaire.Valable,
            Assert.Single(await service.ObtenirCartesEleveAsync(e.EleveId, TestContext.Current.CancellationToken)).Statut);
    }

    [Fact]
    public async Task Remplacer_ou_declarer_perdue_exige_le_droit_de_remplacement()
    {
        var e = await PreparerAsync(CodesPermission.CarteScolaireEmettre);
        var service = new ServiceCartesScolairesLocal();
        var carte = await EmettreAsync(service, e);

        var remplacement = await Assert.ThrowsAsync<DomainException>(() =>
            service.RemplacerAsync(carte.Id, "Perte", TestContext.Current.CancellationToken));
        var perte = await Assert.ThrowsAsync<DomainException>(() =>
            service.DeclarerPerdueAsync(carte.Id, null, TestContext.Current.CancellationToken));

        Assert.Equal("Vous n'avez pas le droit de remplacer une carte scolaire. Demandez à un administrateur de le faire.", remplacement.Message);
        Assert.Equal("Vous n'avez pas le droit de déclarer une carte scolaire perdue. Demandez à un administrateur de le faire.", perte.Message);
    }

    [Fact]
    public async Task Une_carte_perdue_n_est_plus_valable_et_la_suivante_prend_le_rang_2()
    {
        var e = await PreparerAsync(CodesPermission.CarteScolaireEmettre, CodesPermission.CarteScolaireRemplacer);
        var service = new ServiceCartesScolairesLocal();
        var carte = await EmettreAsync(service, e);

        await service.DeclarerPerdueAsync(carte.Id, null, TestContext.Current.CancellationToken);
        var suivante = await EmettreAsync(service, e);

        var cartes = await service.ObtenirCartesEleveAsync(e.EleveId, TestContext.Current.CancellationToken);
        Assert.Equal(StatutCarteScolaire.Perdue, cartes.Single(c => c.Id == carte.Id).Statut);
        Assert.Equal("CSB-0142-26-2", suivante.Numero);
    }

    [Fact]
    public async Task Une_reimpression_est_consignee_au_journal_sous_le_meme_numero()
    {
        var e = await PreparerAsync(CodesPermission.CarteScolaireEmettre);
        var service = new ServiceCartesScolairesLocal();
        var carte = await EmettreAsync(service, e);

        await service.ConsignerReimpressionAsync(carte.Id, TestContext.Current.CancellationToken);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var audit = Assert.Single(await contexte.JournauxAudit.AsNoTracking()
            .Where(a => a.EtablissementId == e.EtablissementId).ToListAsync(TestContext.Current.CancellationToken));
        Assert.Equal(ActionsAudit.Reimpression, audit.Action);
        Assert.Equal(ModulesAudit.Eleve, audit.Module);
        Assert.Equal(carte.Id, audit.EntiteId);
        Assert.Equal("CSB-0142-26-1", System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(audit.NouvellesValeurs!)!["Numero"]);
    }

    /// <summary>RAPPORT.md §221 : le matricule CSB-0142 corrigé chez Aïchatou est redonné à un autre élève. La douchette retrouve une carte
    /// par son numéro : la nouvelle carte ne doit jamais reprendre « CSB-0142-26-1 », déjà porté par la carte d'Aïchatou.</summary>
    [Fact]
    public async Task Un_matricule_redonne_a_un_autre_eleve_ne_reprend_jamais_le_numero_d_une_carte_existante()
    {
        var ct = TestContext.Current.CancellationToken;
        var e = await PreparerAsync(CodesPermission.CarteScolaireEmettre);
        var service = new ServiceCartesScolairesLocal();
        Assert.Equal("CSB-0142-26-1", (await EmettreAsync(service, e)).Numero);

        Eleve autre;
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
        {
            var aichatou = await contexte.Eleves.SingleAsync(x => x.Id == e.EleveId, ct);
            aichatou.ChangerMatricule("CSB-0999", DateTime.UtcNow);
            var inscription = await contexte.Inscriptions.AsNoTracking().SingleAsync(i => i.Id == e.InscriptionId, ct);
            var moussa = new GenieSoft.Domain.Entities.Eleve(e.EtablissementId, "CSB-0142", "Moussa", "Traoré",
                new DateTime(2011, 5, 2, 0, 0, 0, DateTimeKind.Utc), aichatou.StatutEleveId);
            var inscriptionMoussa = new Inscription(e.EtablissementId, moussa.Id, e.AnneeId, inscription.ClasseId, TypeInscription.Nouvelle);
            contexte.AddRange(moussa, inscriptionMoussa);
            await contexte.SaveChangesAsync(ct);
            autre = new Eleve(e.EtablissementId, moussa.Id, inscriptionMoussa.Id, e.AnneeId);
        }

        Assert.Equal("CSB-0142-26-2", (await EmettreAsync(service, autre)).Numero);
    }
}
