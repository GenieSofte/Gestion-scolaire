using GenieSoft.Application.Enseignants.Commands.CreerEnseignant;
using GenieSoft.Application.Enseignants.Commands.ModifierEnseignant;
using Xunit;

namespace GenieSoft.Application.Tests.Enseignants;

public class ValidationInformationsEnseignantTests
{
    private static CreerEnseignantCommand Creation(string? numero, int? annees) =>
        new(Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(), null, null, null, null, null, null, null, numero, annees);

    private static ModifierEnseignantCommand Modification(string? numero, int? annees) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Amadou", "Ibrahim", Guid.NewGuid(), null, null, null, null, null, null, numero, annees);

    [Theory]
    [InlineData(null, null, true)]
    [InlineData("NE-1234567", 0, true)]
    [InlineData("NE-1234567", 60, true)]
    [InlineData(null, -1, false)]
    [InlineData(null, 61, false)]
    public void Les_annees_d_experience_vont_de_0_a_60(string? numero, int? annees, bool valide)
    {
        Assert.Equal(valide, new CreerEnseignantValidator().Validate(Creation(numero, annees)).IsValid);
        Assert.Equal(valide, new ModifierEnseignantValidator().Validate(Modification(numero, annees)).IsValid);
    }

    [Fact]
    public void Un_numero_de_carte_d_identite_de_plus_de_50_caracteres_est_refuse()
    {
        var tropLong = new string('1', 51);

        Assert.False(new CreerEnseignantValidator().Validate(Creation(tropLong, null)).IsValid);
        Assert.False(new ModifierEnseignantValidator().Validate(Modification(tropLong, null)).IsValid);
    }
}
