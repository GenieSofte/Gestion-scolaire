using GenieSoft.Domain.Entities;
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
}
