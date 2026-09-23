using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class JournalAuditNotesTests
{
    [Fact]
    public void Constructeur_cree_une_entree_daudit_valide()
    {
        var etablissementId = Guid.NewGuid();
        var noteId = Guid.NewGuid();
        var effectuePar = Guid.NewGuid();
        var horodatage = new DateTime(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

        var entree = new JournalAuditNotes(
            etablissementId, noteId, "modification", effectuePar, horodatage,
            ancienneValeur: 12, nouvelleValeur: 14, motif: "Erreur de saisie");

        Assert.NotEqual(Guid.Empty, entree.Id);
        Assert.Equal(noteId, entree.NoteId);
        Assert.Equal("modification", entree.Action);
        Assert.Equal(effectuePar, entree.EffectuePar);
        Assert.Equal(12, entree.AncienneValeur);
        Assert.Equal(14, entree.NouvelleValeur);
        Assert.Equal("Erreur de saisie", entree.Motif);
        Assert.Equal(horodatage, entree.DateCreation);
    }

    [Fact]
    public void Constructeur_accepte_une_action_de_exactement_50_caracteres()
    {
        var action = new string('a', 50);
        var entree = new JournalAuditNotes(Guid.NewGuid(), Guid.NewGuid(), action, Guid.NewGuid(), DateTime.UtcNow);
        Assert.Equal(action, entree.Action);
    }

    [Fact]
    public void Constructeur_refuse_une_action_de_51_caracteres()
    {
        var action = new string('a', 51);
        Assert.Throws<DomainException>(() => new JournalAuditNotes(Guid.NewGuid(), Guid.NewGuid(), action, Guid.NewGuid(), DateTime.UtcNow));
    }

    [Fact]
    public void Constructeur_accepte_un_motif_de_exactement_500_caracteres()
    {
        var motif = new string('a', 500);
        var entree = new JournalAuditNotes(Guid.NewGuid(), Guid.NewGuid(), "modification", Guid.NewGuid(), DateTime.UtcNow, motif: motif);
        Assert.Equal(motif, entree.Motif);
    }

    [Fact]
    public void Constructeur_refuse_un_motif_de_501_caracteres()
    {
        var motif = new string('a', 501);
        Assert.Throws<DomainException>(() => new JournalAuditNotes(Guid.NewGuid(), Guid.NewGuid(), "modification", Guid.NewGuid(), DateTime.UtcNow, motif: motif));
    }

    [Fact]
    public void Constructeur_accepte_une_ancienne_valeur_de_exactement_999_99()
    {
        var entree = new JournalAuditNotes(Guid.NewGuid(), Guid.NewGuid(), "modification", Guid.NewGuid(), DateTime.UtcNow, ancienneValeur: 999.99m);
        Assert.Equal(999.99m, entree.AncienneValeur);
    }

    [Fact]
    public void Constructeur_refuse_une_ancienne_valeur_de_1000()
    {
        Assert.Throws<DomainException>(() => new JournalAuditNotes(Guid.NewGuid(), Guid.NewGuid(), "modification", Guid.NewGuid(), DateTime.UtcNow, ancienneValeur: 1000m));
    }

    [Fact]
    public void Constructeur_accepte_une_nouvelle_valeur_de_exactement_999_99()
    {
        var entree = new JournalAuditNotes(Guid.NewGuid(), Guid.NewGuid(), "modification", Guid.NewGuid(), DateTime.UtcNow, nouvelleValeur: 999.99m);
        Assert.Equal(999.99m, entree.NouvelleValeur);
    }

    [Fact]
    public void Constructeur_refuse_une_nouvelle_valeur_de_1000()
    {
        Assert.Throws<DomainException>(() => new JournalAuditNotes(Guid.NewGuid(), Guid.NewGuid(), "modification", Guid.NewGuid(), DateTime.UtcNow, nouvelleValeur: 1000m));
    }
}
