using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Tests.Entities;

public class PaiementTests
{
    [Fact]
    public void Constructeur_cree_un_paiement_valide()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var echeancierId = Guid.NewGuid();
        var modePaiementId = Guid.NewGuid();
        var enregistrePar = Guid.NewGuid();
        var datePaiement = new DateTime(2026, 9, 7, 0, 0, 0, DateTimeKind.Utc);

        var paiement = new Paiement(etablissementId, eleveId, echeancierId, 15000m, datePaiement, modePaiementId, "TXN-123", enregistrePar);

        Assert.NotEqual(Guid.Empty, paiement.Id);
        Assert.Equal(eleveId, paiement.EleveId);
        Assert.Equal(echeancierId, paiement.EcheancierId);
        Assert.Equal(15000m, paiement.Montant);
        Assert.Equal(modePaiementId, paiement.ModePaiementId);
        Assert.Equal("TXN-123", paiement.ReferenceTransaction);
        Assert.Equal(enregistrePar, paiement.EnregistrePar);
        Assert.Null(paiement.RecuId);
    }

    [Fact]
    public void Constructeur_accepte_reference_transaction_et_enregistre_par_nuls()
    {
        var paiement = new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1000m, DateTime.UtcNow, Guid.NewGuid(), null, null);
        Assert.Null(paiement.ReferenceTransaction);
        Assert.Null(paiement.EnregistrePar);
    }

    [Fact]
    public void Constructeur_refuse_eleve_vide()
    {
        Assert.Throws<DomainException>(() => new Paiement(Guid.NewGuid(), Guid.Empty, Guid.NewGuid(), 1000m, DateTime.UtcNow, Guid.NewGuid(), null, null));
    }

    [Fact]
    public void Constructeur_refuse_echeancier_vide()
    {
        Assert.Throws<DomainException>(() => new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.Empty, 1000m, DateTime.UtcNow, Guid.NewGuid(), null, null));
    }

    [Fact]
    public void Constructeur_refuse_mode_paiement_vide()
    {
        Assert.Throws<DomainException>(() => new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1000m, DateTime.UtcNow, Guid.Empty, null, null));
    }

    [Fact]
    public void Constructeur_refuse_montant_negatif_ou_nul()
    {
        Assert.Throws<DomainException>(() => new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 0m, DateTime.UtcNow, Guid.NewGuid(), null, null));
        Assert.Throws<DomainException>(() => new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), -10m, DateTime.UtcNow, Guid.NewGuid(), null, null));
    }

    [Fact]
    public void LierRecu_renseigne_RecuId()
    {
        var paiement = new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1000m, DateTime.UtcNow, Guid.NewGuid(), null, null);
        var recuId = Guid.NewGuid();

        paiement.LierRecu(recuId, DateTime.UtcNow);

        Assert.Equal(recuId, paiement.RecuId);
    }

    [Fact]
    public void Constructeur_refuse_un_montant_trop_grand()
    {
        Assert.Throws<DomainException>(() => new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 10_000_000_000m, DateTime.UtcNow, Guid.NewGuid(), null, null));
    }

    [Fact]
    public void Constructeur_accepte_un_montant_de_exactement_9_999_999_999_99()
    {
        var paiement = new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 9_999_999_999.99m, DateTime.UtcNow, Guid.NewGuid(), null, null);
        Assert.Equal(9_999_999_999.99m, paiement.Montant);
    }

    [Fact]
    public void Constructeur_refuse_une_reference_transaction_trop_longue()
    {
        var reference = new string('a', 101);
        Assert.Throws<DomainException>(() => new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1000m, DateTime.UtcNow, Guid.NewGuid(), reference, null));
    }

    [Fact]
    public void Constructeur_accepte_une_reference_transaction_de_exactement_100_caracteres()
    {
        var reference = new string('a', 100);
        var paiement = new Paiement(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1000m, DateTime.UtcNow, Guid.NewGuid(), reference, null);
        Assert.Equal(reference, paiement.ReferenceTransaction);
    }
}
