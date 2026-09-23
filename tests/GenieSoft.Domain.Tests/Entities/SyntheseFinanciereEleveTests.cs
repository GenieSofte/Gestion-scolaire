using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Tests.Entities;

public class SyntheseFinanciereEleveTests
{
    [Fact]
    public void Constructeur_cree_une_synthese_valide()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();

        var synthese = new SyntheseFinanciereEleve(etablissementId, eleveId, 50000m, 20000m, 30000m, StatutPaiementEleve.Partiel);

        Assert.NotEqual(Guid.Empty, synthese.Id);
        Assert.Equal(eleveId, synthese.EleveId);
        Assert.Equal(50000m, synthese.TotalDu);
        Assert.Equal(20000m, synthese.TotalPaye);
        Assert.Equal(30000m, synthese.SoldeRestant);
        Assert.Equal(StatutPaiementEleve.Partiel, synthese.StatutPaiement);
    }

    [Fact]
    public void Constructeur_refuse_eleve_vide()
    {
        Assert.Throws<DomainException>(() => new SyntheseFinanciereEleve(Guid.NewGuid(), Guid.Empty, 0m, 0m, 0m, StatutPaiementEleve.AJour));
    }

    [Fact]
    public void Recalculer_met_a_jour_tous_les_champs()
    {
        var synthese = new SyntheseFinanciereEleve(Guid.NewGuid(), Guid.NewGuid(), 50000m, 0m, 50000m, StatutPaiementEleve.AJour);

        synthese.Recalculer(50000m, 50000m, 0m, StatutPaiementEleve.Solde, DateTime.UtcNow);

        Assert.Equal(50000m, synthese.TotalPaye);
        Assert.Equal(0m, synthese.SoldeRestant);
        Assert.Equal(StatutPaiementEleve.Solde, synthese.StatutPaiement);
    }

    [Fact]
    public void Constructeur_accepte_un_total_du_de_exactement_9999999999_99()
    {
        var synthese = new SyntheseFinanciereEleve(Guid.NewGuid(), Guid.NewGuid(), 9_999_999_999.99m, 0m, 9_999_999_999.99m, StatutPaiementEleve.AJour);
        Assert.Equal(9_999_999_999.99m, synthese.TotalDu);
    }

    [Fact]
    public void Constructeur_refuse_un_total_du_trop_grand()
    {
        Assert.Throws<DomainException>(() => new SyntheseFinanciereEleve(Guid.NewGuid(), Guid.NewGuid(), 10_000_000_000m, 0m, 0m, StatutPaiementEleve.AJour));
    }

    [Fact]
    public void Constructeur_accepte_un_total_paye_de_exactement_9999999999_99()
    {
        var synthese = new SyntheseFinanciereEleve(Guid.NewGuid(), Guid.NewGuid(), 9_999_999_999.99m, 9_999_999_999.99m, 0m, StatutPaiementEleve.Solde);
        Assert.Equal(9_999_999_999.99m, synthese.TotalPaye);
    }

    [Fact]
    public void Constructeur_refuse_un_total_paye_trop_grand()
    {
        Assert.Throws<DomainException>(() => new SyntheseFinanciereEleve(Guid.NewGuid(), Guid.NewGuid(), 0m, 10_000_000_000m, 0m, StatutPaiementEleve.AJour));
    }

    [Fact]
    public void Constructeur_accepte_un_solde_restant_de_exactement_9999999999_99()
    {
        var synthese = new SyntheseFinanciereEleve(Guid.NewGuid(), Guid.NewGuid(), 9_999_999_999.99m, 0m, 9_999_999_999.99m, StatutPaiementEleve.AJour);
        Assert.Equal(9_999_999_999.99m, synthese.SoldeRestant);
    }

    [Fact]
    public void Constructeur_refuse_un_solde_restant_trop_grand()
    {
        Assert.Throws<DomainException>(() => new SyntheseFinanciereEleve(Guid.NewGuid(), Guid.NewGuid(), 0m, 0m, 10_000_000_000m, StatutPaiementEleve.AJour));
    }

    [Fact]
    public void Recalculer_refuse_un_total_du_trop_grand()
    {
        var synthese = new SyntheseFinanciereEleve(Guid.NewGuid(), Guid.NewGuid(), 0m, 0m, 0m, StatutPaiementEleve.AJour);
        Assert.Throws<DomainException>(() => synthese.Recalculer(10_000_000_000m, 0m, 0m, StatutPaiementEleve.AJour, DateTime.UtcNow));
    }

    [Fact]
    public void Recalculer_refuse_un_total_paye_trop_grand()
    {
        var synthese = new SyntheseFinanciereEleve(Guid.NewGuid(), Guid.NewGuid(), 0m, 0m, 0m, StatutPaiementEleve.AJour);
        Assert.Throws<DomainException>(() => synthese.Recalculer(0m, 10_000_000_000m, 0m, StatutPaiementEleve.AJour, DateTime.UtcNow));
    }

    [Fact]
    public void Recalculer_refuse_un_solde_restant_trop_grand()
    {
        var synthese = new SyntheseFinanciereEleve(Guid.NewGuid(), Guid.NewGuid(), 0m, 0m, 0m, StatutPaiementEleve.AJour);
        Assert.Throws<DomainException>(() => synthese.Recalculer(0m, 0m, 10_000_000_000m, StatutPaiementEleve.AJour, DateTime.UtcNow));
    }
}
