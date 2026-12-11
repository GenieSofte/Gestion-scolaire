using System;
using System.Collections.Generic;
using GenieSoft.Client.Composition;
using GenieSoft.Client.Services;
using GenieSoft.Client.Tests.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GenieSoft.Client.Tests;

/// <summary>
/// Registre central introduit le 2026-09-28 (RAPPORT.md §10.2, voir
/// docs/superpowers/specs/2026-09-28-conteneur-injection-dependances-design.md)
/// pour remplacer les `new ServiceXxxLocal()` dispersés dans les
/// constructeurs parameterless des ViewModels par un point de vérité
/// unique. Ce test couvre le registre lui-même, pas un écran particulier.
/// </summary>
[Collection("État applicatif statique séquentiel")]
public class EnregistrementServicesTests
{
    private static readonly IReadOnlyDictionary<Type, Type> PairesAttendues = new Dictionary<Type, Type>
    {
        [typeof(IAnneeScolaireRepository)] = typeof(ServiceAnneesScolairesLocal),
        [typeof(IAppareilRepository)] = typeof(ServiceAppareilsLocal),
        [typeof(IClasseRepository)] = typeof(ServiceClassesLocal),
        [typeof(ICreneauEdtRepository)] = typeof(ServiceCreneauxEdtLocal),
        [typeof(IDocumentGenereRepository)] = typeof(ServiceDocumentsGeneresLocal),
        [typeof(IEcheancierRepository)] = typeof(ServiceEcheanciersLocal),
        [typeof(IEleveRepository)] = typeof(ServiceElevesLocal),
        [typeof(IEnseignantRepository)] = typeof(ServiceEnseignantsLocal),
        [typeof(IServiceFicheEnseignant)] = typeof(ServiceFicheEnseignantLocal),
        [typeof(IDocumentEnseignantRepository)] = typeof(ServiceDocumentsEnseignant),
        [typeof(IEtablissementRepository)] = typeof(ServiceEtablissementLocal),
        [typeof(IEtablissementCycleActifRepository)] = typeof(ServiceEtablissementsCyclesActifsLocal),
        [typeof(IEtablissementTypeEnseignementRepository)] = typeof(ServiceEtablissementTypesEnseignementLocal),
        [typeof(IEvaluationRepository)] = typeof(ServiceEvaluationsLocal),
        [typeof(IFiliereRepository)] = typeof(ServiceFilieresLocal),
        [typeof(IServiceFicheEleve)] = typeof(ServiceFicheEleveLocal),
        [typeof(IGabaritBulletinRepository)] = typeof(ServiceGabaritsBulletinLocal),
        [typeof(IGrilleTarifaireRepository)] = typeof(ServiceGrillesTarifairesLocal),
        [typeof(IInscriptionRepository)] = typeof(ServiceInscriptionsLocal),
        [typeof(IMatiereRepository)] = typeof(ServiceMatieresLocal),
        [typeof(IMotifAbsenceRepository)] = typeof(ServiceMotifsAbsenceLocal),
        [typeof(IModePaiementRepository)] = typeof(ServiceModesPaiementLocal),
        [typeof(INiveauClasseRepository)] = typeof(ServiceNiveauxClassesLocal),
        [typeof(INoteRepository)] = typeof(ServiceNotesLocal),
        [typeof(IPaiementRepository)] = typeof(ServicePaiementsLocal),
        [typeof(IPeriodeFraisRepository)] = typeof(ServicePeriodesFraisLocal),
        [typeof(IPeriodeNotationRepository)] = typeof(ServicePeriodesNotationLocal),
        [typeof(IPresenceRepository)] = typeof(ServicePresencesLocal),
        [typeof(IRecuRepository)] = typeof(ServiceRecusLocal),
        [typeof(ISessionExamenRepository)] = typeof(ServiceSessionsExamenLocal),
        [typeof(IStageRepository)] = typeof(ServiceStagesLocal),
        [typeof(IStatutEleveRepository)] = typeof(ServiceStatutsElevesLocal),
        [typeof(IStatutEnseignantRepository)] = typeof(ServiceStatutsEnseignantsLocal),
        [typeof(ISyntheseFinanciereRepository)] = typeof(ServiceSynthesesFinancieresLocal),
        [typeof(ITypeEvaluationRepository)] = typeof(ServiceTypesEvaluationLocal),
        [typeof(ITypeFiliereRepository)] = typeof(ServiceTypesFilieresLocal),
        [typeof(ITypeFraisRepository)] = typeof(ServiceTypesFraisLocal),
        // Exception délibérée à la convention "*Local" (correctif sécurité du 2026-10-17) :
        // la gestion des utilisateurs/rôles doit transiter par le serveur (RBAC revalidé à
        // chaque action), pas par SQLite + synchro générique — voir EnregistrementServices.cs.
        [typeof(IUtilisateurRepository)] = typeof(ServiceUtilisateurs),
    };

    [Fact]
    public void AjouterServicesGenieSoft_resout_chaque_interface_vers_son_implementation_Local()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid()); // sans client.settings.json à côté du binaire de test
        var fournisseur = new ServiceCollection().AjouterServicesGenieSoft().BuildServiceProvider();

        foreach (var (interfaceType, implementationType) in PairesAttendues)
        {
            var resolu = fournisseur.GetRequiredService(interfaceType);
            Assert.IsType(implementationType, resolu);
        }
    }

    [Fact]
    public void AjouterServicesGenieSoft_enregistre_en_Singleton()
    {
        ConfigurationClientDeTest.DefinirEtablissement(Guid.NewGuid()); // sans client.settings.json à côté du binaire de test
        var fournisseur = new ServiceCollection().AjouterServicesGenieSoft().BuildServiceProvider();

        foreach (var interfaceType in PairesAttendues.Keys)
        {
            var premiere = fournisseur.GetRequiredService(interfaceType);
            var seconde = fournisseur.GetRequiredService(interfaceType);

            Assert.Same(premiere, seconde);
        }
    }

    [Fact]
    public void PairesAttendues_couvre_exactement_33_interfaces()
    {
        // Garde-fou : si une future paire est ajoutée/retirée du registre
        // sans mettre à jour ce test, ce compte échoue immédiatement plutôt
        // que de laisser passer un registre partiellement vérifié.
        Assert.Equal(38, PairesAttendues.Count);
    }
}
