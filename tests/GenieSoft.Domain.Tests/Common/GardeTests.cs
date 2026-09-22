using GenieSoft.Domain.Common;
using GenieSoft.Domain.Exceptions;
using Xunit;

namespace GenieSoft.Domain.Tests.Common;

public class GardeTests
{
    [Fact]
    public void Longueur_accepte_null()
    {
        Garde.Longueur(null, 10, "Le champ");
    }

    [Fact]
    public void Longueur_accepte_une_chaine_vide()
    {
        Garde.Longueur(string.Empty, 10, "Le champ");
    }

    [Fact]
    public void Longueur_accepte_exactement_la_limite()
    {
        Garde.Longueur(new string('a', 10), 10, "Le champ");
    }

    [Fact]
    public void Longueur_refuse_limite_plus_un()
    {
        var exception = Assert.Throws<DomainException>(() => Garde.Longueur(new string('a', 11), 10, "Le champ"));
        Assert.Equal("Le champ ne peut pas dépasser 10 caractères.", exception.Message);
    }

    [Fact]
    public void Montant_accepte_la_valeur_maximale_decimal_5_2()
    {
        Garde.Montant(999.99m, 5, 2, "x");
    }

    [Fact]
    public void Montant_refuse_le_depassement_decimal_5_2()
    {
        Assert.Throws<DomainException>(() => Garde.Montant(1000m, 5, 2, "x"));
    }

    [Fact]
    public void Montant_refuse_le_depassement_negatif_symetrique()
    {
        Assert.Throws<DomainException>(() => Garde.Montant(-1000m, 5, 2, "x"));
    }

    [Fact]
    public void Montant_accepte_la_valeur_negative_maximale_decimal_5_2()
    {
        Garde.Montant(-999.99m, 5, 2, "x");
    }

    [Fact]
    public void Montant_accepte_la_valeur_maximale_decimal_12_2()
    {
        Garde.Montant(9_999_999_999.99m, 12, 2, "x");
    }

    [Fact]
    public void Montant_refuse_le_depassement_decimal_12_2()
    {
        Assert.Throws<DomainException>(() => Garde.Montant(10_000_000_000.00m, 12, 2, "x"));
    }
}
