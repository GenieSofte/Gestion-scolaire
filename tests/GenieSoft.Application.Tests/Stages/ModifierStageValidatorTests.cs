using GenieSoft.Application.Stages.Commands.ModifierStage;

namespace GenieSoft.Application.Tests.Stages;

public class ModifierStageValidatorTests
{
    private readonly ModifierStageValidator _validateur = new();

    private static ModifierStageCommand Commande(string? appreciation) => new(
        Guid.NewGuid(), Guid.NewGuid(), "Atelier Diallo", null, "Maintenance", Guid.NewGuid(),
        "Issoufou Boubacar", null, null, new DateTime(2026, 3, 1), new DateTime(2026, 3, 29), null, appreciation);

    [Fact]
    public void Refuse_une_appreciation_de_plus_de_2000_caracteres()
    {
        var resultat = _validateur.Validate(Commande(new string('A', 2001)));

        Assert.False(resultat.IsValid);
        Assert.Contains(resultat.Errors, e => e.PropertyName == nameof(ModifierStageCommand.Appreciation));
    }

    [Fact]
    public void Accepte_une_appreciation_de_2000_caracteres_exactement()
    {
        var resultat = _validateur.Validate(Commande(new string('A', 2000)));

        Assert.True(resultat.IsValid);
    }

    [Fact]
    public void Accepte_une_appreciation_absente()
    {
        var resultat = _validateur.Validate(Commande(null));

        Assert.True(resultat.IsValid);
    }
}
