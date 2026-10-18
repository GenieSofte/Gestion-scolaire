using GenieSoft.Application.Eleves.Commands.CreerEleve;
using GenieSoft.Application.Eleves.Commands.ModifierEleve;
using Xunit;

namespace GenieSoft.Application.Tests.Eleves;

/// <summary>L'adresse de l'élève est facultative et bornée à 250 caractères, à la création comme à la modification
/// (RAPPORT.md §106) — même borne que le Domaine et que la colonne.</summary>
public class AdresseEleveValidatorsTests
{
    private static readonly DateTime Naissance = new(2012, 3, 15, 0, 0, 0, DateTimeKind.Utc);

    private static CreerEleveCommand Creation(string? adresse) =>
        new(Guid.NewGuid(), "MAT-001", "Fatima", "Souley", Naissance, Guid.NewGuid(), "F", Adresse: adresse);

    private static ModifierEleveCommand Modification(string? adresse) =>
        new(Guid.NewGuid(), Guid.NewGuid(), "Fatima", "Souley", Naissance, "F", Adresse: adresse);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Quartier Boukoki, Niamey")]
    public void La_creation_accepte_une_adresse_vide_ou_courte(string? adresse) =>
        Assert.True(new CreerEleveValidator().Validate(Creation(adresse)).IsValid);

    [Fact]
    public void La_creation_accepte_250_caracteres_et_refuse_251()
    {
        Assert.True(new CreerEleveValidator().Validate(Creation(new string('A', 250))).IsValid);
        Assert.False(new CreerEleveValidator().Validate(Creation(new string('A', 251))).IsValid);
    }

    [Fact]
    public void La_modification_accepte_250_caracteres_et_refuse_251()
    {
        Assert.True(new ModifierEleveValidator().Validate(Modification(new string('A', 250))).IsValid);
        Assert.False(new ModifierEleveValidator().Validate(Modification(new string('A', 251))).IsValid);
    }

    [Fact]
    public void La_modification_accepte_une_adresse_absente() =>
        Assert.True(new ModifierEleveValidator().Validate(Modification(null)).IsValid);
}
