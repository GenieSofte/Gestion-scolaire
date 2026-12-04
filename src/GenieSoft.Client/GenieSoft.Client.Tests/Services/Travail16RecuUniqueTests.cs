using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Travail 16 sur une VRAIE base SQLite locale : un paiement de plusieurs frais donne un seul reçu ; l'annuler (motif et mot de passe)
/// annule toutes ses lignes et rend à chaque frais son reste à payer. Chaque test crée son propre établissement (base de test partagée).</summary>
[Collection("État applicatif statique séquentiel")]
public class Travail16RecuUniqueTests : IDisposable
{
    public Travail16RecuUniqueTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private const string MotDePasse = "Secret-1234567";

    private sealed record Monde(Guid EleveId, Guid ModeId, Guid[] Echeanciers);

    private static async Task<Monde> CreerMondeAsync(int nombreFrais, params string[] permissions)
    {
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "École de Test", Secteur.Prive);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..14], new LocalPasswordHasher().Hacher(MotDePasse), "Mariama Issa");
        var actif = new StatutEleve($"A{Guid.NewGuid():N}"[..10], "Actif", false, etablissement.Id, true);
        var eleve = new Eleve(etablissement.Id, $"M{Guid.NewGuid():N}"[..10], "Awa", "Kader", new DateTime(2012, 4, 9), actif.Id, "Féminin", "Niamey", null, null, null);
        var annee = new AnneeScolaire(etablissement.Id, "En cours", DateTime.Today.AddMonths(-2), DateTime.Today.AddMonths(8));
        var periode = new PeriodeFrais($"T1-{Guid.NewGuid():N}"[..20], "1er trimestre", false, etablissement.Id);
        var mode = new ModePaiement($"ESP-{Guid.NewGuid():N}"[..20], "Espèces", false, etablissement.Id);
        contexte.AddRange(etablissement, utilisateur, actif, eleve, annee, periode, mode);
        var echeanciers = Enumerable.Range(1, nombreFrais).Select(i =>
        {
            var type = new TypeFrais($"Frais {i}", null, obligatoire: true, recurrent: false, null, false, etablissement.Id);
            contexte.Add(type);
            return new Echeancier(etablissement.Id, eleve.Id, type.Id, periode.Id, annee.Id, 10_000m * i, DateTime.Today.AddDays(i));
        }).ToList();
        contexte.AddRange(echeanciers);
        await contexte.SaveChangesAsync(Ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Mariama Issa", permissions);
        return new Monde(eleve.Id, mode.Id, [.. echeanciers.Select(e => e.Id)]);
    }

    private static Task<System.Collections.Generic.IReadOnlyList<Guid>> PayerAsync(Monde m, string numero, params decimal[] montants) =>
        new ServicePaiementsLocal().CreerPaiementsAsync(new CreerPaiementsApiRequest(m.EleveId, m.ModeId, DateTime.Today,
            [.. montants.Select((montant, i) => new PaiementLigneApiRequest(m.Echeanciers[i], montant, numero, null, null))]), Ct);

    [Theory]
    [InlineData(5)]
    [InlineData(1)]
    public async Task Un_paiement_de_plusieurs_frais_donne_un_seul_recu_au_total_exact(int nombreFrais)
    {
        var monde = await CreerMondeAsync(nombreFrais, CodesPermission.PaiementCreer);
        var numero = $"REC-{Guid.NewGuid():N}"[..20];
        var montants = Enumerable.Range(1, nombreFrais).Select(i => 5_000m * i).ToArray();

        await PayerAsync(monde, numero, montants);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var recu = await contexte.Recus.SingleAsync(r => r.EleveId == monde.EleveId, Ct);
        var lignes = await contexte.Paiements.Where(p => p.EleveId == monde.EleveId).ToListAsync(Ct);
        Assert.Equal(numero, recu.NumeroRecu);
        Assert.Equal(nombreFrais, lignes.Count);
        Assert.All(lignes, p => Assert.Equal(recu.Id, p.RecuId));
        Assert.Equal(lignes.Sum(p => p.Montant), recu.Montant);
        Assert.Equal(montants.Sum(), recu.Montant);
    }

    [Fact]
    public async Task Annuler_le_recu_annule_toutes_ses_lignes_et_recalcule_le_reste_a_payer()
    {
        var monde = await CreerMondeAsync(2, CodesPermission.PaiementCreer, CodesPermission.RecuAnnuler);
        var numero = $"REC-{Guid.NewGuid():N}"[..20];
        await PayerAsync(monde, numero, 10_000m, 5_000m);
        Guid recuId;
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
            recuId = (await contexte.Recus.SingleAsync(r => r.EleveId == monde.EleveId, Ct)).Id;

        var avis = await new ServiceRecusLocal().AnnulerRecuAsync(recuId, "Erreur de saisie", MotDePasse, Ct);

        Assert.Equal($"AN-{numero}", avis);
        await using var apres = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var recu = await apres.Recus.SingleAsync(r => r.Id == recuId, Ct);
        Assert.True(recu.Annule);
        Assert.Equal("Erreur de saisie", recu.MotifAnnulation);
        var echeanciers = await apres.Echeanciers.Where(e => monde.Echeanciers.Contains(e.Id)).ToListAsync(Ct);
        Assert.All(echeanciers, e => Assert.Equal(0m, e.MontantPaye));
        Assert.Equal(30_000m, echeanciers.Sum(e => e.Solde));
    }

    [Fact]
    public async Task Un_mauvais_mot_de_passe_ne_modifie_rien()
    {
        var monde = await CreerMondeAsync(1, CodesPermission.PaiementCreer, CodesPermission.RecuAnnuler);
        await PayerAsync(monde, $"REC-{Guid.NewGuid():N}"[..20], 10_000m);
        Guid recuId;
        await using (var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut())
            recuId = (await contexte.Recus.SingleAsync(r => r.EleveId == monde.EleveId, Ct)).Id;

        await Assert.ThrowsAsync<DomainException>(() => new ServiceRecusLocal().AnnulerRecuAsync(recuId, "Erreur de saisie", "faux", Ct));

        await using var apres = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.False((await apres.Recus.SingleAsync(r => r.Id == recuId, Ct)).Annule);
    }

    [Fact]
    public async Task Sans_le_droit_recu_annuler_l_annulation_est_refusee()
    {
        var monde = await CreerMondeAsync(1, CodesPermission.PaiementCreer);
        await PayerAsync(monde, $"REC-{Guid.NewGuid():N}"[..20], 10_000m);

        var ex = await Assert.ThrowsAsync<DomainException>(() => new ServiceRecusLocal().AnnulerRecuAsync(Guid.NewGuid(), "Erreur de saisie", MotDePasse, Ct));
        Assert.Contains("annuler un reçu", ex.Message);
    }
}
