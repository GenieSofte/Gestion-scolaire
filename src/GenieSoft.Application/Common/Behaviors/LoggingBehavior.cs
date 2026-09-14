using MediatR;
using Microsoft.Extensions.Logging;

namespace GenieSoft.Application.Common.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger) => _logger = logger;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var nomRequete = typeof(TRequest).Name;
        _logger.LogInformation("Traitement de {Requete}", nomRequete);

        try
        {
            var reponse = await next();
            _logger.LogInformation("{Requete} traitée avec succès", nomRequete);
            return reponse;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "{Requete} a échoué", nomRequete);
            throw;
        }
    }
}
