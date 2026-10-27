using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la modale "Générer un document" (2026-09-20), qui remplace
/// l'ancien bouton "Télécharger" inerte de documents.html pour les types
/// Certificat/Carte scolaire (l'« Attestation » a été supprimée le 2026-10-23, Point 14.3).
/// </summary>
public class GenererDocumentViewModelTests
{
    private static readonly EleveApiDto Eleve = new(Guid.NewGuid(), "NE-0001", "Aïcha", "Moussa", Guid.NewGuid(), true);

    private sealed class FakeDocumentGenereRepository : IDocumentGenereRepository
    {
        public CreerDocumentGenereApiRequest? DernierDocument { get; private set; }
        public Task<IReadOnlyList<DocumentGenereApiDto>> ObtenirDocumentsGeneresAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<DocumentGenereApiDto>>([]);
        public Task<Guid> CreerDocumentGenereAsync(CreerDocumentGenereApiRequest requete, CancellationToken ct)
        {
            DernierDocument = requete;
            return Task.FromResult(Guid.NewGuid());
        }

        public Task SupprimerDocumentGenereAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();
    }

    [Fact]
    public async Task GenererAsync_refuse_sans_eleve()
    {
        var documents = new FakeDocumentGenereRepository();
        var vm = new GenererDocumentViewModel([Eleve], documents);

        await vm.GenererCommand.ExecuteAsync(null);

        Assert.NotNull(vm.ErreurEleve);
        Assert.Null(documents.DernierDocument);
    }

    [Fact]
    public async Task GenererAsync_envoie_leleve_et_le_type_par_defaut()
    {
        var documents = new FakeDocumentGenereRepository();
        var vm = new GenererDocumentViewModel([Eleve], documents) { EleveSelectionne = Eleve };

        await vm.GenererCommand.ExecuteAsync(null);

        Assert.NotNull(documents.DernierDocument);
        Assert.Equal(Eleve.Id, documents.DernierDocument!.EleveId);
        Assert.Equal("certificat_scolarite", documents.DernierDocument.TypeDocument);
    }

    [Fact]
    public void Seul_le_certificat_est_propose_la_carte_s_etablit_depuis_son_ecran()
    {
        var vm = new GenererDocumentViewModel([Eleve], new FakeDocumentGenereRepository());

        // Plus d'attestation (§124), plus de carte « générée » sans numéro : la carte s'établit dans son registre (RAPPORT.md §127.6-D, lot 3).
        Assert.Equal(["certificat_scolarite"], vm.TypesDisponibles.Select(t => t.CodeServeur));
        Assert.Equal("certificat_scolarite", vm.TypeSelectionne.CodeServeur);
    }

    [Fact]
    public async Task GenererAsync_envoie_le_type_selectionne()
    {
        var documents = new FakeDocumentGenereRepository();
        var vm = new GenererDocumentViewModel([Eleve], documents)
        {
            EleveSelectionne = Eleve,
            TypeSelectionne = new OptionTypeDocumentGenere("Certificat de scolarité", "certificat_scolarite"),
        };

        await vm.GenererCommand.ExecuteAsync(null);

        Assert.Equal("certificat_scolarite", documents.DernierDocument!.TypeDocument);
    }
}
