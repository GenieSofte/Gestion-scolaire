using GenieSoft.Application.SynthesesFinancieres;
using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Xunit;

namespace GenieSoft.Application.Tests.SynthesesFinancieres;

public class SyntheseFinanciereCalculateurTests
{
    [Fact]
    public void Calculer_retourne_AJour_quand_aucun_echeancier()
    {
        var (totalDu, totalPaye, soldeRestant, statut) = SyntheseFinanciereCalculateur.Calculer(new List<Echeancier>());

        Assert.Equal(0m, totalDu);
        Assert.Equal(0m, totalPaye);
        Assert.Equal(0m, soldeRestant);
        Assert.Equal(StatutPaiementEleve.AJour, statut);
    }

    [Fact]
    public void Calculer_retourne_AJour_quand_aucun_paiement_effectue()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);

        var (totalDu, totalPaye, soldeRestant, statut) = SyntheseFinanciereCalculateur.Calculer(new List<Echeancier> { echeancier });

        Assert.Equal(50000m, totalDu);
        Assert.Equal(0m, totalPaye);
        Assert.Equal(50000m, soldeRestant);
        Assert.Equal(StatutPaiementEleve.AJour, statut);
    }

    [Fact]
    public void Calculer_retourne_Partiel_quand_un_paiement_partiel_existe()
    {
        var echeancier = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 50000m, null);
        echeancier.AppliquerPaiement(20000m, DateTime.UtcNow);

        var (totalDu, totalPaye, soldeRestant, statut) = SyntheseFinanciereCalculateur.Calculer(new List<Echeancier> { echeancier });

        Assert.Equal(50000m, totalDu);
        Assert.Equal(20000m, totalPaye);
        Assert.Equal(30000m, soldeRestant);
        Assert.Equal(StatutPaiementEleve.Partiel, statut);
    }

    [Fact]
    public void Calculer_retourne_Solde_quand_tout_est_paye_sur_plusieurs_echeanciers()
    {
        var e1 = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 20000m, null);
        var e2 = new Echeancier(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.Parse("20262027-0000-0000-0000-000000000001"), 30000m, null);
        e1.AppliquerPaiement(20000m, DateTime.UtcNow);
        e2.AppliquerPaiement(30000m, DateTime.UtcNow);

        var (totalDu, totalPaye, soldeRestant, statut) = SyntheseFinanciereCalculateur.Calculer(new List<Echeancier> { e1, e2 });

        Assert.Equal(50000m, totalDu);
        Assert.Equal(50000m, totalPaye);
        Assert.Equal(0m, soldeRestant);
        Assert.Equal(StatutPaiementEleve.Solde, statut);
    }
}
