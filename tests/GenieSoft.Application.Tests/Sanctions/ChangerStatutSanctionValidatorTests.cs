using GenieSoft.Application.Sanctions.Commands.ChangerStatutSanction;
using GenieSoft.Domain.Enums;

namespace GenieSoft.Application.Tests.Sanctions;

public class ChangerStatutSanctionValidatorTests
{
    private readonly ChangerStatutSanctionValidator _validateur = new();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Refuse_annulation_sans_motif(string? motifAnnulation)
    {
        var commande = new ChangerStatutSanctionCommand(
            Guid.NewGuid(), Guid.NewGuid(), StatutSanction.Annulee, null, motifAnnulation);

        var resultat = _validateur.Validate(commande);

        Assert.False(resultat.IsValid);
        Assert.Contains(resultat.Errors, e => e.PropertyName == nameof(ChangerStatutSanctionCommand.MotifAnnulation));
    }

    [Fact]
    public void Accepte_annulation_avec_motif()
    {
        var commande = new ChangerStatutSanctionCommand(
            Guid.NewGuid(), Guid.NewGuid(), StatutSanction.Annulee, null, "Erreur de saisie");

        var resultat = _validateur.Validate(commande);

        Assert.True(resultat.IsValid);
    }

    [Fact]
    public void Accepte_transition_non_annulation_sans_motif()
    {
        var commande = new ChangerStatutSanctionCommand(
            Guid.NewGuid(), Guid.NewGuid(), StatutSanction.EnCours, null, null);

        var resultat = _validateur.Validate(commande);

        Assert.True(resultat.IsValid);
    }
}
