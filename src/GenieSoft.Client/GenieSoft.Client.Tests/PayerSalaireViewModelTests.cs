using System;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Finances;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>Modale « Payer le salaire » de l'onglet Salaires (spec 2026-11-03).</summary>
public class PayerSalaireViewModelTests
{
    private static readonly Guid EnseignantId = Guid.NewGuid();
    private static readonly DateTime Novembre = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly ModePaiementApiDto Especes = new(Guid.NewGuid(), "ESPECES", "Espèces", true, null);

    private static LigneSalaire Ligne(ModeRemuneration mode, decimal montant, decimal paye, EtatSalaire etat) =>
        new(EnseignantId, "Zeinabou Moussa", new RemunerationApiDto(EnseignantId, mode, montant), paye,
            mode == ModeRemuneration.Mensuel ? montant - paye : null, etat);

    private static (PayerSalaireViewModel Vm, Func<bool?> Resultat) Creer(LigneSalaire ligne, FakeSalairesRepository salaires)
    {
        var vm = new PayerSalaireViewModel(ligne, Novembre, [Especes], salaires);
        bool? resultat = null;
        vm.Rattacher(r => resultat = r);
        return (vm, () => resultat);
    }

    [Fact]
    public void Un_mensuel_propose_le_reste_du_mois_et_rappelle_ce_qui_est_deja_paye()
    {
        var (vm, _) = Creer(Ligne(ModeRemuneration.Mensuel, 150_000m, 100_000m, EtatSalaire.Partiel), new FakeSalairesRepository());

        Assert.Equal(50_000m, vm.Montant);
        Assert.Equal("Déjà payé ce mois : 100 000 FCFA", vm.DejaPayeAffiche);
        Assert.False(vm.EstHoraire);
    }

    [Fact]
    public void Un_horaire_recalcule_le_montant_avec_les_heures()
    {
        var (vm, _) = Creer(Ligne(ModeRemuneration.Horaire, 2_000m, 0m, EtatSalaire.NonPaye), new FakeSalairesRepository());

        vm.NombreHeures = 12.5m;

        Assert.True(vm.EstHoraire);
        Assert.Equal(25_000m, vm.Montant);
        Assert.Null(vm.DejaPayeAffiche);
    }

    [Fact]
    public async Task Un_mois_deja_entierement_paye_demande_une_confirmation_avant_d_enregistrer()
    {
        var salaires = new FakeSalairesRepository();
        var (vm, resultat) = Creer(Ligne(ModeRemuneration.Mensuel, 150_000m, 150_000m, EtatSalaire.Paye), salaires);
        vm.Montant = 150_000m;

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.True(vm.DemandeConfirmationDoublePaiement);
        Assert.Empty(salaires.Paiements);

        await vm.ConfirmerDoublePaiementCommand.ExecuteAsync(null);

        Assert.Single(salaires.Paiements);
        Assert.True(resultat());
    }

    [Fact]
    public async Task Enregistrer_transmet_l_enseignant_le_mois_les_heures_et_le_mode()
    {
        var salaires = new FakeSalairesRepository();
        var (vm, resultat) = Creer(Ligne(ModeRemuneration.Horaire, 2_000m, 0m, EtatSalaire.NonPaye), salaires);
        vm.NombreHeures = 10m;
        vm.Reference = " VIR-001 ";

        await vm.EnregistrerCommand.ExecuteAsync(null);

        var paiement = Assert.Single(salaires.Paiements);
        Assert.Equal(EnseignantId, paiement.EnseignantId);
        Assert.Equal(Novembre, paiement.MoisPaye);
        Assert.Equal(10m, paiement.NombreHeures);
        Assert.Equal(20_000m, paiement.Montant);
        Assert.Equal(Especes.Id, paiement.ModePaiementId);
        Assert.Equal("VIR-001", paiement.Reference);
        Assert.True(resultat());
    }

    [Fact]
    public async Task Un_montant_vide_affiche_une_erreur()
    {
        var salaires = new FakeSalairesRepository();
        var (vm, _) = Creer(Ligne(ModeRemuneration.Horaire, 2_000m, 0m, EtatSalaire.NonPaye), salaires);

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Le montant doit être strictement positif.", vm.ErreurMontant);
        Assert.Empty(salaires.Paiements);
    }

    [Fact]
    public async Task Des_heures_hors_bornes_affichent_une_erreur()
    {
        var salaires = new FakeSalairesRepository();
        var (vm, _) = Creer(Ligne(ModeRemuneration.Horaire, 2_000m, 0m, EtatSalaire.NonPaye), salaires);
        vm.NombreHeures = 401m;

        await vm.EnregistrerCommand.ExecuteAsync(null);

        Assert.Equal("Le nombre d'heures doit être compris entre 0 et 400.", vm.ErreurHeures);
        Assert.Empty(salaires.Paiements);
    }
}
