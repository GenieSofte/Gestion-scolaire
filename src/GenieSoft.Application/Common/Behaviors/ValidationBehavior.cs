using FluentValidation;
using GenieSoft.Application.Common.Exceptions;
using MediatR;

namespace GenieSoft.Application.Common.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validateurs;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validateurs) => _validateurs = validateurs;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (!_validateurs.Any())
            return await next();

        var contexte = new ValidationContext<TRequest>(request);
        var echecs = new List<FluentValidation.Results.ValidationFailure>();

        foreach (var validateur in _validateurs)
        {
            var resultat = await validateur.ValidateAsync(contexte, ct);
            echecs.AddRange(resultat.Errors);
        }

        if (echecs.Count > 0)
            throw new ErreurValidationException(echecs.Select(e => e.ErrorMessage));

        return await next();
    }
}
