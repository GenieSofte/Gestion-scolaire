using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Entities;

public class NoteTests
{
    [Fact]
    public void Constructeur_cree_une_note_non_absente_par_defaut()
    {
        var etablissementId = Guid.NewGuid();
        var evaluationId = Guid.NewGuid();
        var eleveId = Guid.NewGuid();
        var creePar = Guid.NewGuid();

        var note = new Note(etablissementId, evaluationId, eleveId, valeur: 15, creePar: creePar);

        Assert.NotEqual(Guid.Empty, note.Id);
        Assert.Equal(evaluationId, note.EvaluationId);
        Assert.Equal(eleveId, note.EleveId);
        Assert.Equal(15, note.Valeur);
        Assert.False(note.Absent);
        Assert.Equal(creePar, note.CreePar);
        Assert.Null(note.ModifiePar);
    }

    [Fact]
    public void Constructeur_accepte_un_eleve_absent_sans_valeur()
    {
        var note = new Note(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), valeur: null, absent: true);

        Assert.Null(note.Valeur);
        Assert.True(note.Absent);
    }

    [Fact]
    public void Modifier_change_la_valeur_labsence_et_lauteur()
    {
        var note = new Note(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), valeur: 12);
        var modifiePar = Guid.NewGuid();
        var maintenant = new DateTime(2026, 9, 5, 10, 0, 0, DateTimeKind.Utc);

        note.Modifier(nouvelleValeur: 14, absent: false, modifiePar: modifiePar, maintenant: maintenant);

        Assert.Equal(14, note.Valeur);
        Assert.False(note.Absent);
        Assert.Equal(modifiePar, note.ModifiePar);
    }

    [Fact]
    public void Constructeur_accepte_une_valeur_de_exactement_999_99()
    {
        var note = new Note(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), valeur: 999.99m);
        Assert.Equal(999.99m, note.Valeur);
    }

    [Fact]
    public void Constructeur_refuse_une_valeur_de_1000()
    {
        Assert.Throws<DomainException>(() => new Note(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), valeur: 1000m));
    }

    [Fact]
    public void Modifier_refuse_une_nouvelle_valeur_de_1000()
    {
        var note = new Note(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), valeur: 12);
        Assert.Throws<DomainException>(() => note.Modifier(nouvelleValeur: 1000m, absent: false, modifiePar: Guid.NewGuid(), maintenant: DateTime.UtcNow));
    }
}
