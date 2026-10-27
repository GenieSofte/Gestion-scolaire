using System;
using System.Linq;
using System.Threading.Tasks;
using GenieSoft.Client.Data;
using GenieSoft.Client.Services;
using GenieSoft.Client.Utilitaires;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Signature et cachet sur le poste (RAPPORT.md §127.5, lot 4) : déposer, remplacer (même ligne), retirer, choisir le numérique ; le droit de
/// la direction ; le journal garde l'empreinte, jamais l'image. Utilise la base locale de test.</summary>
[Collection("État applicatif statique séquentiel")]
public class ServiceVisuelsOfficielsLocalTests : IDisposable
{
    public ServiceVisuelsOfficielsLocalTests() => SessionUtilisateur.Fermer();

    public void Dispose() => SessionUtilisateur.Fermer();

    private static async Task<Guid> PreparerAsync(params string[] permissions)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        var etablissement = new Etablissement(Guid.NewGuid(), "Complexe Scolaire Babari", Secteur.Prive);
        var utilisateur = new Utilisateur(etablissement.Id, $"u{Guid.NewGuid():N}"[..20], new LocalPasswordHasher().Hacher("x"), "Moussa Garba");
        contexte.Etablissements.Add(etablissement);
        contexte.Utilisateurs.Add(utilisateur);
        await contexte.SaveChangesAsync(ct);

        ConfigurationClientDeTest.DefinirEtablissement(etablissement.Id);
        SessionUtilisateur.Ouvrir(null, utilisateur.Id, "Moussa Garba", permissions);
        return etablissement.Id;
    }

    /// <summary>Une vraie signature traitée : un trait d'encre sur une feuille blanche, passé par <see cref="TraitementVisuelOfficiel"/>.</summary>
    private static byte[] Signature(int epaisseur = 10)
    {
        using var bitmap = new SKBitmap(800, 400);
        using (var toile = new SKCanvas(bitmap))
        {
            toile.Clear(SKColors.White);
            using var encre = new SKPaint { Color = new SKColor(20, 30, 90), StrokeWidth = epaisseur, IsAntialias = true };
            toile.DrawLine(100, 200, 700, 250, encre);
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var donnees = image.Encode(SKEncodedImageFormat.Png, 100);
        return TraitementVisuelOfficiel.Traiter(donnees.ToArray(), TypeVisuelOfficiel.Signature).Png!;
    }

    [Fact]
    public async Task Sans_le_droit_de_la_direction_rien_n_est_ecrit()
    {
        await PreparerAsync(CodesPermission.EtablissementModifier);
        var service = new ServiceVisuelsOfficielsLocal();

        var erreur = await Assert.ThrowsAsync<DomainException>(() =>
            service.DeposerAsync(TypeVisuelOfficiel.Signature, Signature(), TestContext.Current.CancellationToken));

        Assert.Equal("Seule la direction peut gérer la signature et le cachet de l'établissement. Demandez-lui de le faire.", erreur.Message);
        Assert.Empty(await service.ObtenirAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Deposer_puis_remplacer_garde_une_seule_image_et_consigne_l_empreinte_sans_l_image()
    {
        var ct = TestContext.Current.CancellationToken;
        var etablissementId = await PreparerAsync(CodesPermission.EtablissementSignatureGerer);
        var service = new ServiceVisuelsOfficielsLocal();
        var premiere = Signature();
        var seconde = Signature(18);

        await service.DeposerAsync(TypeVisuelOfficiel.Signature, premiere, ct);
        await service.DeposerAsync(TypeVisuelOfficiel.Signature, seconde, ct);

        var visuel = Assert.Single(await service.ObtenirAsync(ct));
        Assert.Equal(seconde, visuel.Png);
        Assert.Equal("Moussa Garba", visuel.DeposePar);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.Single(await contexte.VisuelsOfficiels.Where(v => v.EtablissementId == etablissementId).ToListAsync(ct));
        var journal = await contexte.JournauxAudit.Where(j => j.EtablissementId == etablissementId).OrderBy(j => j.Horodatage).ToListAsync(ct);
        Assert.Equal([ActionsAudit.DepotVisuelOfficiel, ActionsAudit.RemplacementVisuelOfficiel], journal.Select(j => j.Action));
        Assert.All(journal, j => Assert.DoesNotContain(Convert.ToBase64String(seconde)[..40], j.NouvellesValeurs ?? string.Empty));
        Assert.Contains("Empreinte", journal[1].NouvellesValeurs);
    }

    [Fact]
    public async Task Retirer_rend_la_zone_vide_et_se_consigne()
    {
        var ct = TestContext.Current.CancellationToken;
        var etablissementId = await PreparerAsync(CodesPermission.EtablissementSignatureGerer);
        var service = new ServiceVisuelsOfficielsLocal();
        await service.DeposerAsync(TypeVisuelOfficiel.Cachet, Signature(), ct);

        await service.RetirerAsync(TypeVisuelOfficiel.Cachet, ct);

        Assert.Empty(await service.ObtenirAsync(ct));
        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.Contains(await contexte.JournauxAudit.Where(j => j.EtablissementId == etablissementId).Select(j => j.Action).ToListAsync(ct),
            a => a == ActionsAudit.RetraitVisuelOfficiel);
    }

    [Fact]
    public async Task Retirer_une_image_absente_donne_un_message_clair()
    {
        await PreparerAsync(CodesPermission.EtablissementSignatureGerer);

        var erreur = await Assert.ThrowsAsync<DomainException>(() =>
            new ServiceVisuelsOfficielsLocal().RetirerAsync(TypeVisuelOfficiel.Cachet, TestContext.Current.CancellationToken));

        Assert.Equal("Aucune image de cachet n'est enregistrée sur ce poste.", erreur.Message);
    }

    [Fact]
    public async Task Choisir_la_signature_numerique_est_enregistre_sur_l_etablissement()
    {
        var ct = TestContext.Current.CancellationToken;
        var etablissementId = await PreparerAsync(CodesPermission.EtablissementSignatureGerer);

        await new ServiceVisuelsOfficielsLocal().ChoisirSignatureNumeriqueAsync(true, ct);

        await using var contexte = GenieSoftLocalDbContext.OuvrirBaseParDefaut();
        Assert.True((await contexte.Etablissements.SingleAsync(e => e.Id == etablissementId, ct)).SignatureNumeriqueCarte);
    }
}
