using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Documents;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Notes;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>« Exporter » d'une ligne du tableau « Génération par classe » (Notes &amp; bulletins, RAPPORT.md §117) : les pages de la
/// classe sont préparées pour la période choisie à l'écran ; toute impossibilité est dite en clair, jamais avalée.</summary>
[Collection("État applicatif statique séquentiel")]
public class NotesExportBulletinsTests : IDisposable
{
    public NotesExportBulletinsTests() => Nettoyer();

    public void Dispose() => Nettoyer();

    private static void Nettoyer()
    {
        ServiceModal.Instance.ModalActif = null;
        SessionUtilisateur.Fermer();
        ContexteSaisieNotes.Reinitialiser();
    }

    /// <summary>Deux pages de la classe du bulletin 1, ou la panne fournie ; retient chaque demande.</summary>
    private sealed class DocumentsFixes(Exception? panne = null) : IServiceDocumentsBulletin
    {
        public List<(Guid ClasseId, Guid PeriodeId)> Demandes { get; } = [];

        public Task<PagesBulletinsClasse> ConstruireClasseAsync(Guid classeId, Guid periodeId, CancellationToken ct)
        {
            Demandes.Add((classeId, periodeId));
            if (panne is not null) return Task.FromException<PagesBulletinsClasse>(panne);

            var (apercu, eleve) = ConstructeurDocumentBulletinTests.Bulletin1();
            var page = ConstructeurDocumentBulletin.Construire(ConstructeurDocumentBulletinTests.Entree(apercu, eleve));
            return Task.FromResult(new PagesBulletinsClasse("6ème A", "Trimestre 1", [page, page], []));
        }
    }

    private static ClasseBulletinLigne Ligne(BancNotes banc) => new(banc.IdClasse, "6ème A", 3, 2, "11,50", ClasseBulletinLigne.LibelleGeneres);

    [Fact]
    public async Task Exporter_une_classe_prepare_ses_pages_pour_la_periode_choisie()
    {
        var documents = new DocumentsFixes();
        var banc = await BancNotes.CreerAsync(preparer: b => b.Documents = documents);

        var export = await banc.Vm.PreparerExportClasseAsync(Ligne(banc), FormatExportBulletin.Pdf);

        Assert.NotNull(export);
        Assert.Equal(2, export.Pages.Count);
        Assert.Equal((banc.IdClasse, banc.Vm.PeriodeSelectionnee!.Id), Assert.Single(documents.Demandes));
        Assert.Equal("bulletins-6eme-a-trimestre-1-2025-2026.pdf", export.NomFichier);
        Assert.False(banc.Vm.EstExportEnCours);
        Assert.Null(banc.Vm.MessageEchec);
    }

    [Fact]
    public async Task Un_export_impossible_affiche_sa_raison_puis_le_resultat_remplace_le_message()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.Documents = new DocumentsFixes(
            new ApercuBulletinImpossibleException("Aucun bulletin n'a encore été généré pour cette classe sur cette période.")));

        Assert.Null(await banc.Vm.PreparerExportClasseAsync(Ligne(banc), FormatExportBulletin.Word));
        Assert.Equal("Aucun bulletin n'a encore été généré pour cette classe sur cette période.", banc.Vm.MessageEchec);
        Assert.False(banc.Vm.EstExportEnCours);

        banc.Vm.ConfirmerExport("Les 2 bulletins de 6ème A sont enregistrés : b.docx.");
        Assert.Null(banc.Vm.MessageEchec);
        Assert.Equal("Les 2 bulletins de 6ème A sont enregistrés : b.docx.", banc.Vm.MessageConfirmation);
    }

    [Fact]
    public async Task Une_panne_technique_est_dite_sans_texte_technique()
    {
        var banc = await BancNotes.CreerAsync(preparer: b => b.Documents = new DocumentsFixes(
            new InvalidOperationException("SQLite Error 11: database disk image is malformed")));

        Assert.Null(await banc.Vm.PreparerExportClasseAsync(Ligne(banc), FormatExportBulletin.Pdf));

        Assert.StartsWith("Les bulletins de 6ème A n'ont pas pu être préparés.", banc.Vm.MessageEchec);
        Assert.DoesNotContain("SQLite", banc.Vm.MessageEchec);
    }

    [Fact]
    public async Task Sans_service_d_export_l_ecran_le_dit()
    {
        var banc = await BancNotes.CreerAsync();

        Assert.Null(await banc.Vm.PreparerExportClasseAsync(Ligne(banc), FormatExportBulletin.Pdf));
        Assert.Equal("L'export des bulletins n'est pas disponible sur ce poste.", banc.Vm.MessageEchec);
    }
}
