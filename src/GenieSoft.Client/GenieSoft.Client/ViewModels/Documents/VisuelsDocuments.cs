using System;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Documents;

/// <summary>Signature et cachet numériques pour les documents officiels (certificat, bulletin ; RAPPORT.md §149), quand l'établissement a choisi
/// « Signature et cachet numériques ». Toujours tolérant : sans service ou en cas d'erreur, le document garde ses zones à signer et tamponner à la
/// main, jamais une erreur.</summary>
public static class VisuelsDocuments
{
    public static async Task<VisuelsCarte> ChargerAsync(bool signatureNumerique, CancellationToken ct)
    {
        if (!signatureNumerique) return VisuelsCarte.Aucun;
        try
        {
            var service = ConteneurApplication.Fournisseur.GetService<IServiceVisuelsOfficiels>();
            return service is null ? VisuelsCarte.Aucun : PreparationCartesScolaires.Visuels(await service.ObtenirAsync(ct));
        }
        catch (Exception)
        {
            return VisuelsCarte.Aucun;
        }
    }
}
