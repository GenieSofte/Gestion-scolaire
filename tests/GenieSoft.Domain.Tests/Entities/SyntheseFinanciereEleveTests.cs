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
}
