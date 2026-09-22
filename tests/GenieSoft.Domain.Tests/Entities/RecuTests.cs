using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;

namespace GenieSoft.Domain.Tests.Entities;

public class RecuTests
{
    [Fact]
    public void Constructeur_cree_un_recu_valide_lie_a_un_paiement()
    {
        var etablissementId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var paiementId = Guid.NewGuid();
        var emisPar = Guid.NewGuid();
        var dateEmission = new DateTime(2026, 9, 7, 0, 0, 0, DateTimeKind.Utc);

        var recu = new Recu(etablissementId, "REC-0001", eleveId, paiementId, 25000m, "Frais de scolarité", dateEmission, emisPar);

        Assert.NotEqual(Guid.Empty, recu.Id);
        Assert.Equal("REC-0001", recu.NumeroRecu);
        Assert.Equal(eleveId, recu.EleveId);
        Assert.Equal(paiementId, recu.PaiementId);
        Assert.Equal(25000m, recu.Montant);
        Assert.Equal("Frais de scolarité", recu.Motif);
        Assert.Equal(emisPar, recu.EmisPar);
        Assert.False(recu.Annule);
        Assert.Null(recu.MotifAnnulation);
    }

    [Fact]
    public void Constructeur_accepte_paiement_et_motif_nuls()
    {
        var recu = new Recu(Guid.NewGuid(), "REC-0002", Guid.NewGuid(), null, 1000m, null, DateTime.UtcNow, null);
        Assert.Null(recu.PaiementId);
        Assert.Null(recu.Motif);
        Assert.Null(recu.EmisPar);
    }

    [Fact]
    public void Constructeur_refuse_numero_recu_vide()
    {
        Assert.Throws<DomainException>(() => new Recu(Guid.NewGuid(), "", Guid.NewGuid(), null, 1000m, null, DateTime.UtcNow, null));
    }

    [Fact]
    public void Constructeur_refuse_eleve_vide()
    {
        Assert.Throws<DomainException>(() => new Recu(Guid.NewGuid(), "REC-0003", Guid.Empty, null, 1000m, null, DateTime.UtcNow, null));
    }

    [Fact]
    public void Constructeur_refuse_montant_negatif_ou_nul()
    {
        Assert.Throws<DomainException>(() => new Recu(Guid.NewGuid(), "REC-0004", Guid.NewGuid(), null, 0m, null, DateTime.UtcNow, null));
        Assert.Throws<DomainException>(() => new Recu(Guid.NewGuid(), "REC-0005", Guid.NewGuid(), null, -50m, null, DateTime.UtcNow, null));
    }

    [Fact]
    public void Annuler_marque_le_recu_annule_avec_motif()
    {
        var recu = new Recu(Guid.NewGuid(), "REC-0006", Guid.NewGuid(), null, 1000m, null, DateTime.UtcNow, null);

        recu.Annuler("Erreur de saisie", DateTime.UtcNow);

        Assert.True(recu.Annule);
        Assert.Equal("Erreur de saisie", recu.MotifAnnulation);
    }

    [Fact]
    public void Annuler_refuse_un_recu_deja_annule()
    {
        var recu = new Recu(Guid.NewGuid(), "REC-0007", Guid.NewGuid(), null, 1000m, null, DateTime.UtcNow, null);
        recu.Annuler("Première annulation", DateTime.UtcNow);

        Assert.Throws<DomainException>(() => recu.Annuler("Deuxième annulation", DateTime.UtcNow));
    }

    [Fact]
    public void Constructeur_refuse_un_numero_recu_trop_long()
    {
        var numero = new string('a', 51);
        Assert.Throws<DomainException>(() => new Recu(Guid.NewGuid(), numero, Guid.NewGuid(), null, 1000m, null, DateTime.UtcNow, null));
    }

    [Fact]
    public void Constructeur_accepte_un_numero_recu_de_exactement_50_caracteres()
    {
        var numero = new string('a', 50);
        var recu = new Recu(Guid.NewGuid(), numero, Guid.NewGuid(), null, 1000m, null, DateTime.UtcNow, null);
        Assert.Equal(numero, recu.NumeroRecu);
    }

    [Fact]
    public void Constructeur_refuse_un_montant_trop_grand()
    {
        Assert.Throws<DomainException>(() => new Recu(Guid.NewGuid(), "REC-0010", Guid.NewGuid(), null, 10_000_000_000m, null, DateTime.UtcNow, null));
    }

    [Fact]
    public void Constructeur_refuse_un_motif_trop_long()
    {
        var motif = new string('a', 251);
        Assert.Throws<DomainException>(() => new Recu(Guid.NewGuid(), "REC-0011", Guid.NewGuid(), null, 1000m, motif, DateTime.UtcNow, null));
    }

    [Fact]
    public void Constructeur_accepte_un_motif_de_exactement_250_caracteres()
    {
        var motif = new string('a', 250);
        var recu = new Recu(Guid.NewGuid(), "REC-0012", Guid.NewGuid(), null, 1000m, motif, DateTime.UtcNow, null);
        Assert.Equal(motif, recu.Motif);
    }

    [Fact]
    public void Annuler_accepte_un_motif_annulation_de_exactement_250_caracteres()
    {
        var recu = new Recu(Guid.NewGuid(), "REC-0013", Guid.NewGuid(), null, 1000m, null, DateTime.UtcNow, null);
        var motif = new string('a', 250);

        recu.Annuler(motif, DateTime.UtcNow);

        Assert.Equal(motif, recu.MotifAnnulation);
    }

    [Fact]
    public void Annuler_refuse_un_motif_annulation_de_251_caracteres()
    {
        var recu = new Recu(Guid.NewGuid(), "REC-0014", Guid.NewGuid(), null, 1000m, null, DateTime.UtcNow, null);
        var motif = new string('a', 251);

        Assert.Throws<DomainException>(() => recu.Annuler(motif, DateTime.UtcNow));
    }
}
