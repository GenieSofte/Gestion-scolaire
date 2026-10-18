using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Client.ViewModels.Modals;
using GenieSoft.Domain.Exceptions;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.ViewModels.Eleves;

/// <summary>Prépare les deux modales financières EXISTANTES (« Enregistrer un paiement », « Assigner des frais ») pour UN élève, verrouillé dans la modale (RAPPORT.md §106). Rien n'est réécrit :
/// les modales, leurs règles et leurs messages sont ceux de l'écran Finances ; seuls leurs arguments sont rassemblés ici, à la demande (un clic), à partir des dépôts du conteneur.</summary>
internal static class ModalesFinancesEleve
{
    public static async Task<EnregistrerPaiementViewModel> CreerPaiementAsync(Guid eleveId, IServiceFicheEleve fiche)
    {
        var services = ConteneurApplication.Fournisseur;
        var ct = CancellationToken.None;

        var eleve = await fiche.ObtenirEleveAsync(eleveId, ct) ?? throw new DomainException("Élève introuvable.");
        var echeanciersRepository = services.GetRequiredService<IEcheancierRepository>();
        var echeanciers = (await echeanciersRepository.ObtenirEcheanciersAsync(ct)).Where(e => e.EleveId == eleveId).ToList();
        var types = await services.GetRequiredService<ITypeFraisRepository>().ObtenirTypesFraisAsync(ct);
        var periodes = await services.GetRequiredService<IPeriodeFraisRepository>().ObtenirPeriodesFraisAsync(ct);
        var modesRepository = services.GetRequiredService<IModePaiementRepository>();
        var modes = await modesRepository.ObtenirModesPaiementAsync(ct);

        return new EnregistrerPaiementViewModel(
            eleve, [eleve], echeanciers, types.ToDictionary(t => t.Id, t => t.Nom), periodes.ToDictionary(p => p.Id, p => p.Libelle), modes,
            modesRepository, services.GetRequiredService<IPaiementRepository>(), echeanciersRepository);
    }

    public static async Task<AssignerFraisViewModel> CreerAssignationAsync(Guid eleveId, IServiceFicheEleve fiche)
    {
        var services = ConteneurApplication.Fournisseur;
        var ct = CancellationToken.None;

        var eleve = await fiche.ObtenirEleveAsync(eleveId, ct) ?? throw new DomainException("Élève introuvable.");
        var inscriptions = await services.GetRequiredService<IInscriptionRepository>().ObtenirInscriptionsAsync(ct);
        var typesRepository = services.GetRequiredService<ITypeFraisRepository>();
        var periodesRepository = services.GetRequiredService<IPeriodeFraisRepository>();

        return new AssignerFraisViewModel(
            eleve, [eleve], inscriptions, await typesRepository.ObtenirTypesFraisAsync(ct), await periodesRepository.ObtenirPeriodesFraisAsync(ct),
            typesRepository, periodesRepository, services.GetRequiredService<IEcheancierRepository>(), services.GetRequiredService<IGrilleTarifaireRepository>());
    }
}
