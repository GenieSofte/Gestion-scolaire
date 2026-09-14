using FluentValidation;
using GenieSoft.Application.Common.Behaviors;
using GenieSoft.Application.Common.Exceptions;
using MediatR;
using Xunit;

namespace GenieSoft.Application.Tests.Common.Behaviors;

public sealed record CommandeDeTest(string Nom) : IRequest<string>;

public sealed class CommandeDeTestValidator : AbstractValidator<CommandeDeTest>
{
    public CommandeDeTestValidator() => RuleFor(x => x.Nom).NotEmpty();
}

public class ValidationBehaviorTests
{
    [Fact]
    public async Task Handle_leve_ErreurValidationException_si_la_commande_est_invalide()
    {
        var comportement = new ValidationBehavior<CommandeDeTest, string>(new[] { new CommandeDeTestValidator() });

        await Assert.ThrowsAsync<ErreurValidationException>(() =>
            comportement.Handle(new CommandeDeTest(""), () => Task.FromResult("resultat"), CancellationToken.None));
    }

    [Fact]
    public async Task Handle_appelle_le_prochain_delegue_si_la_commande_est_valide()
    {
        var comportement = new ValidationBehavior<CommandeDeTest, string>(new[] { new CommandeDeTestValidator() });

        var resultat = await comportement.Handle(new CommandeDeTest("Aminata"), () => Task.FromResult("resultat"), CancellationToken.None);

        Assert.Equal("resultat", resultat);
    }

    [Fact]
    public async Task Handle_appelle_directement_le_delegue_si_aucun_validateur_nest_enregistre()
    {
        var comportement = new ValidationBehavior<CommandeDeTest, string>(Array.Empty<CommandeDeTestValidator>());

        var resultat = await comportement.Handle(new CommandeDeTest(""), () => Task.FromResult("resultat"), CancellationToken.None);

        Assert.Equal("resultat", resultat);
    }
}
