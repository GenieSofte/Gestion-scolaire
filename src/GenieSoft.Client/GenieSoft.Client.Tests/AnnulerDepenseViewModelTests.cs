using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Couvre la modale "Annuler une dépense" — motif obligatoire, jamais de suppression physique
/// (traçabilité comptable, même raisonnement que l'annulation d'un reçu). Audit équipe
/// pluridisciplinaire dédié à l'interface principale du module Finances (RAPPORT.md).
/// </summary>
public class AnnulerDepenseViewModelTests
{
    private sealed class FakeDepenseRepository : IDepenseRepository
    {
        public (Guid Id, string Motif)? DerniereAnnulation { get; private set; }
        public Exception? Echec { get; set; }
        public Task<IReadOnlyList<DepenseApiDto>> ObtenirDepensesAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<Guid> CreerDepenseAsync(CreerDepenseApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task AnnulerDepenseAsync(Guid id, string motifAnnulation, CancellationToken ct)
        {
            if (Echec is not null) throw Echec;
            DerniereAnnulation = (id, motifAnnulation);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task ConfirmerAsync_refuse_un_motif_vide()
    {
        var depenses = new FakeDepenseRepository();
        var vm = new AnnulerDepenseViewModel(Guid.NewGuid(), "SONABEL — 15 000 FCFA", depenses);

        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal("Le motif d'annulation est obligatoire.", vm.ErreurMotif);
        Assert.Null(depenses.DerniereAnnulation);
    }

    [Fact]
    public async Task ConfirmerAsync_annule_avec_le_motif_saisi()
    {
        var depenses = new FakeDepenseRepository();
        var id = Guid.NewGuid();
        var vm = new AnnulerDepenseViewModel(id, "SONABEL — 15 000 FCFA", depenses)
        {
            MotifAnnulation = "Saisie en double",
        };

        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal((id, "Saisie en double"), depenses.DerniereAnnulation);
    }

    [Fact]
    public async Task ConfirmerAsync_catche_DomainException()
    {
        var depenses = new FakeDepenseRepository { Echec = new DomainException("Cette dépense est déjà annulée.") };
        var vm = new AnnulerDepenseViewModel(Guid.NewGuid(), "SONABEL", depenses) { MotifAnnulation = "Motif" };

        await vm.ConfirmerCommand.ExecuteAsync(null);

        Assert.Equal("Cette dépense est déjà annulée.", vm.MessageErreur);
    }
}
