using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Client.ViewModels.Parametres;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Aucune couverture n'existait jusqu'ici pour cette modale. Ajoutée en
/// balayant le projet pour le même bug que "coefficient en double"
/// (2026-10-01, MatieresFicheViewModel) : ServiceGrillesTarifairesLocal.
/// ModifierGrilleTarifaireAsync lève DomainException ("Grille tarifaire
/// introuvable.") si la grille a disparu entre l'ouverture de cette modale
/// et l'enregistrement — ce catch manquait ici aussi.
/// </summary>
public class ModifierGrilleTarifaireViewModelTests
{
    private sealed class FakeGrilleTarifaireRepository : IGrilleTarifaireRepository
    {
        public bool DoitRefuserCommeIntrouvable { get; set; }

        public Task<IReadOnlyList<GrilleTarifaireApiDto>> ObtenirGrillesTarifairesAsync(CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task<Guid> CreerGrilleTarifaireAsync(CreerGrilleTarifaireApiRequest requete, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task ModifierGrilleTarifaireAsync(Guid grilleTarifaireId, ModifierGrilleTarifaireApiRequest requete, CancellationToken ct)
        {
            if (DoitRefuserCommeIntrouvable)
                throw new DomainException("Grille tarifaire introuvable.");

            return Task.CompletedTask;
        }

        public Task ArchiverGrilleTarifaireAsync(Guid grilleTarifaireId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");

        public Task<decimal?> ResoudreMontantSuggereAsync(Guid typeFraisId, Guid periodeFraisId, Guid classeId, CancellationToken ct)
            => throw new NotSupportedException("Non utilisé par ce test.");
    }

    [Fact]
    public async Task EnregistrerAsync_affiche_un_message_clair_si_la_grille_a_disparu_au_lieu_de_planter()
    {
        var grilles = new FakeGrilleTarifaireRepository { DoitRefuserCommeIntrouvable = true };
        var ligne = new GrilleTarifaireLigne(Guid.NewGuid(), "Scolarité — Annuel", "Public", ["Général"], null, "—", 25000m);
        var vm = new ModifierGrilleTarifaireViewModel(ligne, grilles);
        vm.Montant = 30000m;

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Grille tarifaire introuvable.", vm.MessageErreur);
        Assert.False(vm.EstEnCours);
    }
}
