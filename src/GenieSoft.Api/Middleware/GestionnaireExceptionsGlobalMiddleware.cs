using GenieSoft.Application.Common.Exceptions;
using GenieSoft.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GenieSoft.Api.Middleware;

/// <summary>Intercepte les exceptions non gérées de tout le pipeline et les traduit en réponses HTTP JSON cohérentes.</summary>
public sealed class GestionnaireExceptionsGlobalMiddleware
{
    private readonly RequestDelegate _suivant;
    private readonly ILogger<GestionnaireExceptionsGlobalMiddleware> _logger;

    /// <summary>Initialise une nouvelle instance de <see cref="GestionnaireExceptionsGlobalMiddleware"/>.</summary>
    public GestionnaireExceptionsGlobalMiddleware(RequestDelegate suivant, ILogger<GestionnaireExceptionsGlobalMiddleware> logger)
    {
        _suivant = suivant;
        _logger = logger;
    }

    /// <summary>Exécute le pipeline suivant et convertit toute exception métier ou technique en réponse HTTP appropriée (400/401/403/404/409/423/500).</summary>
    /// <param name="contexte">Le contexte HTTP de la requête courante.</param>
    public async Task InvokeAsync(HttpContext contexte)
    {
        try
        {
            await _suivant(contexte);
        }
        catch (Exception ex) when (!contexte.Response.HasStarted)
        {
            var (statut, message, erreurInterne) = ex switch
            {
                ErreurValidationException v => (StatusCodes.Status400BadRequest, string.Join(" ", v.Erreurs), false),
                IdentifiantsInvalidesException => (StatusCodes.Status401Unauthorized, GenieSoft.Domain.Regles.PolitiqueConnexion.MessageIdentifiantsInvalides, false),
                MotDePasseActuelIncorrectException mdpi => (StatusCodes.Status400BadRequest, mdpi.Message, false),
                CodeSecoursInvalideException csi => (StatusCodes.Status400BadRequest, csi.Message, false),
                CompteVerrouilleException => (StatusCodes.Status423Locked, "Compte temporairement verrouillé.", false),
                CompteDesactiveException => (StatusCodes.Status403Forbidden, "Compte désactivé.", false),
                MotDePasseTemporaireExpireException mte => (StatusCodes.Status403Forbidden, mte.Message, false),
                EtablissementSuspenduException es => (StatusCodes.Status403Forbidden, es.Message, false),
                NomUtilisateurDejaPrisException nd => (StatusCodes.Status409Conflict, nd.Message, false),
                CycleDejaActifException cd => (StatusCodes.Status409Conflict, cd.Message, false),
                TypeEnseignementDejaActifException td => (StatusCodes.Status409Conflict, td.Message, false),
                GrilleTarifaireDejaExistanteException gt => (StatusCodes.Status409Conflict, gt.Message, false),
                InscriptionDejaExistanteException id => (StatusCodes.Status409Conflict, id.Message, false),
                PaysDejaExistantException pd => (StatusCodes.Status409Conflict, pd.Message, false),
                RessourceReferenceeIntrouvableException rr => (StatusCodes.Status404NotFound, rr.Message, false),
                AdministrateurPrincipalProtegeException app => (StatusCodes.Status403Forbidden, app.Message, false),
                DomainException => (StatusCodes.Status400BadRequest, "La requête ne respecte pas une règle métier.", false),
                DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } }
                    => (StatusCodes.Status409Conflict, "Cette ressource existe déjà.", false),
                DbUpdateException => (StatusCodes.Status400BadRequest, "La requête viole une contrainte de la base de données.", false),
                _ => (StatusCodes.Status500InternalServerError, "Une erreur interne est survenue.", true)
            };

            if (erreurInterne)
                _logger.LogError(ex, "Exception non gérée sur {Chemin}", contexte.Request.Path);
            else
                _logger.LogWarning(ex, "Exception métier gérée sur {Chemin}", contexte.Request.Path);

            contexte.Response.StatusCode = statut;
            contexte.Response.ContentType = "application/json";
            await contexte.Response.WriteAsJsonAsync(new { erreur = message });
        }
    }
}
