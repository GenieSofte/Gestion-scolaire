using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Parametres;
using Xunit;

namespace GenieSoft.Client.Tests.Services;

/// <summary>Blocage du bulletin en cas d'impayé (RAPPORT.md §137) : qui est bloqué, pour quel montant, et seulement si le réglage est actif.</summary>
public class ServiceImpayesBulletinTests
{
    private static readonly DateTime Aujourdhui = new(2026, 10, 27);
    private static readonly Guid Awa = Guid.NewGuid();
    private static readonly Guid Moussa = Guid.NewGuid();

    private static EcheancierApiDto Echeance(Guid eleve, DateTime? date, decimal solde) =>
        new(Guid.NewGuid(), eleve, Guid.NewGuid(), Guid.NewGuid(), 50_000m, date, 50_000m - solde, solde,
            solde > 0 ? StatutEcheancierApi.Actif : StatutEcheancierApi.Solde);

    [Fact]
    public void Seules_les_echeances_passees_et_non_reglees_bloquent_et_leurs_soldes_s_additionnent()
    {
        var bloques = ServiceImpayesBulletin.Calculer(
        [
            Echeance(Awa, new DateTime(2026, 10, 1), 25_000m),
            Echeance(Awa, new DateTime(2026, 9, 1), 5_000m),
            Echeance(Moussa, new DateTime(2026, 9, 1), 0m),           // réglée
            Echeance(Moussa, Aujourdhui, 10_000m),                    // échue demain seulement
            Echeance(Moussa, new DateTime(2026, 12, 1), 10_000m),     // à venir
            Echeance(Moussa, null, 10_000m),                          // sans date : jamais échue
        ], Aujourdhui);

        Assert.Equal(30_000m, Assert.Single(bloques, b => b.Key == Awa).Value);
        Assert.False(bloques.ContainsKey(Moussa));
    }

    [Fact]
    public void Seuls_les_impayes_de_l_annee_du_bulletin_bloquent()
    {
        var annee = Guid.NewGuid();
        var anneePrecedente = Guid.NewGuid();
        var passee = new DateTime(2026, 9, 1);
        var bloques = ServiceImpayesBulletin.Calculer(
        [
            Echeance(Awa, passee, 1_000m) with { AnneeScolaireId = anneePrecedente },
            Echeance(Moussa, passee, 2_000m) with { AnneeScolaireId = annee },
        ], Aujourdhui, annee);

        Assert.False(bloques.ContainsKey(Awa));
        Assert.Equal(2_000m, bloques[Moussa]);
    }

    [Fact]
    public async Task Rien_n_est_bloque_quand_le_reglage_est_desactive()
    {
        var etablissement = new FauxEtablissement();
        etablissement.Etablissement = etablissement.Etablissement with { BlocageBulletinSiImpaye = false };
        var service = new ServiceImpayesBulletin(etablissement, new FauxEcheanciers([Echeance(Awa, new DateTime(2020, 1, 1), 1_000m)]));

        Assert.Empty(await service.ElevesBloquesAsync(null, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Le_reglage_actif_bloque_l_eleve_en_retard()
    {
        var etablissement = new FauxEtablissement();
        etablissement.Etablissement = etablissement.Etablissement with { BlocageBulletinSiImpaye = true };
        var service = new ServiceImpayesBulletin(etablissement, new FauxEcheanciers([Echeance(Awa, new DateTime(2020, 1, 1), 1_000m)]));

        Assert.Equal(1_000m, (await service.ElevesBloquesAsync(null, TestContext.Current.CancellationToken))[Awa]);
    }

    [Fact]
    public void Le_message_nomme_l_eleve_le_montant_et_ce_qu_il_faut_faire()
    {
        Assert.Equal(
            "Le bulletin de Awa Issa ne peut pas être exporté ni imprimé : 25 000 FCFA d'échéances échues restent à régler. "
            + "Enregistrez le paiement dans Finances, ou désactivez ce blocage dans Paramètres › Académique › Règles.",
            ServiceImpayesBulletin.MessageEleveBloque("Awa Issa", 25_000m));
    }

    private sealed class FauxEcheanciers(IReadOnlyList<EcheancierApiDto> echeanciers) : IEcheancierRepository
    {
        public Task<IReadOnlyList<EcheancierApiDto>> ObtenirEcheanciersAsync(CancellationToken ct) => Task.FromResult(echeanciers);
        public Task<Guid> CreerEcheancierAsync(CreerEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task ModifierEcheancierAsync(Guid id, ModifierEcheancierApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> CreerEcheanciersAsync(CreerEcheanciersApiRequest requete, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<AssignationEleveApiDto>> ObtenirAssignationsParEleveAsync(CancellationToken ct) => throw new NotSupportedException();
    }
}
