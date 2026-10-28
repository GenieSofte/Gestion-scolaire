using GenieSoft.Domain.Regles;
using Xunit;

namespace GenieSoft.Domain.Tests.Regles;

/// <summary>Délai de justification d'une absence (RAPPORT.md §138) : le dernier jour du délai est encore dans le délai.</summary>
public class ReglesJustificationAbsenceTests
{
    private static readonly DateTime Absence = new(2026, 10, 12);

    [Theory]
    [InlineData(12, false)] // le jour même
    [InlineData(17, false)] // dernier jour du délai de 5 jours
    [InlineData(18, true)]
    public void Le_delai_compte_le_dernier_jour(int jour, bool horsDelai) =>
        Assert.Equal(horsDelai, ReglesJustificationAbsence.EstHorsDelai(Absence, 5, new DateTime(2026, 10, jour, 23, 59, 0)));

    [Fact]
    public void Un_delai_de_zero_jour_n_autorise_que_le_jour_meme()
    {
        Assert.False(ReglesJustificationAbsence.EstHorsDelai(Absence, 0, Absence));
        Assert.True(ReglesJustificationAbsence.EstHorsDelai(Absence, 0, Absence.AddDays(1)));
    }

    [Fact]
    public void Le_message_donne_le_delai_la_date_et_la_date_limite()
    {
        Assert.Equal(
            "Le délai de justification (5 jours) est dépassé pour l'absence du 12/10/2026 : il fallait la justifier au plus tard le 17/10/2026. "
            + "Seul un utilisateur autorisé (la direction) peut encore la justifier.",
            ReglesJustificationAbsence.MessageHorsDelai(Absence, 5));
        Assert.Contains("(1 jour)", ReglesJustificationAbsence.MessageHorsDelai(Absence, 1));
    }
}
