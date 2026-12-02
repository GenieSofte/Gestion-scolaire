using System;
using GenieSoft.Client.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Client.Composition;

/// <summary>
/// Point de vérité unique : quelle implémentation chaque interface de
/// GenieSoft.Client.Services résout. Remplace les `new ServiceXxxLocal()`
/// dispersés dans les constructeurs parameterless des ViewModels (voir
/// RAPPORT.md §10.2 et docs/superpowers/specs/2026-09-28-conteneur-injection-dependances-design.md).
/// Toutes les implémentations enregistrées ici sont sans état (chaque
/// méthode ouvre son propre GenieSoftLocalDbContext) — Singleton est donc
/// sûr et ne change aucun comportement observable par rapport aux `new()`
/// qu'il remplace.
/// </summary>
public static class EnregistrementServices
{
    public static IServiceCollection AjouterServicesGenieSoft(this IServiceCollection services)
    {
        services.AddSingleton<IAffectationEnseignantRepository, ServiceAffectationsEnseignantsLocal>();
        services.AddSingleton<IAnneeScolaireRepository, ServiceAnneesScolairesLocal>();
        services.AddSingleton<IAppareilRepository, ServiceAppareilsLocal>();
        services.AddSingleton<IBulletinRepository, ServiceBulletinsLocal>();
        // Calcul des bulletins sur le poste par le moteur du Domaine (RAPPORT.md §116) : sans état, il lit les services locaux ci-dessous.
        services.AddSingleton<IServiceApercuBulletin, ServiceApercuBulletin>();
        // Pages A4 d'une classe entière pour l'export PDF / Word (RAPPORT.md §117) : sans état, lit les mêmes services locaux.
        services.AddSingleton<IServiceImpayesBulletin, ServiceImpayesBulletin>();
        services.AddSingleton<IServiceMatricules, ServiceMatriculesLocal>();
        services.AddSingleton<IServiceDocumentsBulletin, ServiceDocumentsBulletin>();
        services.AddSingleton<IClasseRepository, ServiceClassesLocal>();
        services.AddSingleton<IServiceCartesScolaires, ServiceCartesScolairesLocal>();
        services.AddSingleton<IServiceVisuelsOfficiels, ServiceVisuelsOfficielsLocal>();
        services.AddSingleton<ICategorieDepenseRepository, ServiceCategoriesDepenseLocal>();
        services.AddSingleton<ICoefficientMatiereRepository, ServiceCoefficientsMatiereLocal>();
        services.AddSingleton<IChangementsSortantsRepository, ServiceChangementsSortantsLocal>();
        services.AddSingleton<ICreneauEdtRepository, ServiceCreneauxEdtLocal>();
        services.AddSingleton<IServicePeriodesEdt, ServicePeriodesEdtLocal>();
        services.AddSingleton<IDepenseRepository, ServiceDepensesLocal>();
        services.AddSingleton<ISalairesRepository, ServiceSalairesLocal>();
        services.AddSingleton<IDocumentEleveRepository, ServiceDocumentsEleveLocal>();
        services.AddSingleton<IDocumentGenereRepository, ServiceDocumentsGeneresLocal>();
        services.AddSingleton<IEcheancierRepository, ServiceEcheanciersLocal>();
        services.AddSingleton<IEleveRepository, ServiceElevesLocal>();
        services.AddSingleton<IServiceFicheEleve, ServiceFicheEleveLocal>();
        services.AddSingleton<IEleveTuteurRepository, ServiceElevesTuteursLocal>();
        services.AddSingleton<IEnseignantRepository, ServiceEnseignantsLocal>();
        services.AddSingleton<IServiceFicheEnseignant, ServiceFicheEnseignantLocal>();
        // Documents d'enseignant : SEUL service resté en ligne (HTTP) — pas de table locale ni de synchronisation des fichiers (Phase 3 du RAPPORT.md §107). Enregistré ici plutôt que
        // construit à la main par le ViewModel, pour pouvoir être remplacé dans les tests et plus tard par une version hors ligne.
        services.AddSingleton<IDocumentEnseignantRepository, ServiceDocumentsEnseignant>();
        services.AddSingleton<IEtablissementRepository, ServiceEtablissementLocal>();
        services.AddSingleton<IEtablissementCycleActifRepository, ServiceEtablissementsCyclesActifsLocal>();
        services.AddSingleton<IEtablissementTypeEnseignementRepository, ServiceEtablissementTypesEnseignementLocal>();
        services.AddSingleton<IEvaluationRepository, ServiceEvaluationsLocal>();
        services.AddSingleton<IFiliereRepository, ServiceFilieresLocal>();
        services.AddSingleton<IGabaritBulletinRepository, ServiceGabaritsBulletinLocal>();
        services.AddSingleton<IModelesBulletinRepository, ServiceModelesBulletinLocal>();
        services.AddSingleton<IGrilleTarifaireRepository, ServiceGrillesTarifairesLocal>();
        services.AddSingleton<IInscriptionRepository, ServiceInscriptionsLocal>();
        services.AddSingleton<IJournalAuditRepository, ServiceJournalAuditLocal>();
        services.AddSingleton<IJournalSynchronisationRepository, ServiceJournalSynchronisationLocal>();
        services.AddSingleton<IServicePhotoEleve, ServicePhotoEleve>();
        services.AddSingleton<IServiceLicenceAppareil, ServiceLicenceAppareil>();
        services.AddSingleton<IServiceReverificationMotDePasse, ServiceReverificationMotDePasse>();
        services.AddSingleton<IServiceDependants, ServiceDependantsLocal>();
        services.AddSingleton<IMatiereRepository, ServiceMatieresLocal>();
        services.AddSingleton<IMotifAbsenceRepository, ServiceMotifsAbsenceLocal>();
        services.AddSingleton<IModePaiementRepository, ServiceModesPaiementLocal>();
        services.AddSingleton<INiveauClasseRepository, ServiceNiveauxClassesLocal>();
        services.AddSingleton<INoteRepository, ServiceNotesLocal>();
        services.AddSingleton<IChoixNotesRepository, ServiceChoixNotesLocal>();
        services.AddSingleton<IServiceReouvertureEvaluation, ServiceReouvertureEvaluationLocal>();
        services.AddSingleton<IServiceOrganisationEdt, ServiceOrganisationEdtLocal>();
        services.AddSingleton<IConseilClasseRepository, ServiceConseilClasseLocal>();
        services.AddSingleton<GenieSoft.Client.ViewModels.Modals.IFabriqueConseilClasse, GenieSoft.Client.ViewModels.Modals.FabriqueConseilClasse>();
        services.AddSingleton<IHistoriqueNotesRepository, ServiceHistoriqueNotesLocal>();
        services.AddSingleton<IPaiementRepository, ServicePaiementsLocal>();
        services.AddSingleton<IPeriodeFraisRepository, ServicePeriodesFraisLocal>();
        services.AddSingleton<IPeriodeNotationRepository, ServicePeriodesNotationLocal>();
        services.AddSingleton<IPresenceRepository, ServicePresencesLocal>();
        services.AddSingleton<IRecuRepository, ServiceRecusLocal>();
        services.AddSingleton<IRoleRepository, ServiceRolesLocal>();
        services.AddSingleton<ISessionExamenRepository, ServiceSessionsExamenLocal>();
        services.AddSingleton<IStageRepository, ServiceStagesLocal>();
        services.AddSingleton<IStatutEleveRepository, ServiceStatutsElevesLocal>();
        services.AddSingleton<IStatutEnseignantRepository, ServiceStatutsEnseignantsLocal>();
        services.AddSingleton<ISyntheseFinanciereRepository, ServiceSynthesesFinancieresLocal>();
        services.AddSingleton<ITuteurRepository, ServiceTuteursLocal>();
        services.AddSingleton<ITypeDocumentRepository, ServiceTypesDocumentLocal>();
        services.AddSingleton<ITypeEvaluationRepository, ServiceTypesEvaluationLocal>();
        services.AddSingleton<ITypeFiliereRepository, ServiceTypesFilieresLocal>();
        services.AddSingleton<ITypeFraisRepository, ServiceTypesFraisLocal>();
        // Exception délibérée à la convention "*Local" ci-dessus (correctif sécurité du
        // 2026-10-17) : la gestion des utilisateurs/rôles doit transiter par le serveur
        // (permissions RBAC revalidées à chaque action), jamais par SQLite + synchro
        // générique — voir PousserChangementsHandler.TraiterChangementAsync et
        // EnregistrementServicesTests pour le contexte complet.
        services.AddSingleton<IUtilisateurRepository, ServiceUtilisateurs>();
        services.AddSingleton<IServiceMonCompte, ServiceMonCompteLocal>();

        // Seul enregistrement de cette méthode qui n'est pas Singleton "par
        // commodité" comme les repositories ci-dessus : ServiceSynchronisationArrierePlan
        // porte un vrai état mutable partagé (boucle de fond, curseur,
        // verrou de cycle) et DOIT rester une seule et même instance pour
        // tout le processus — RAPPORT.md §78, nécessaire pour que
        // l'indicateur du pied de sidebar (AppShell) et MainViewModel
        // (qui l'a démarré à la connexion) parlent bien du même cycle.
        services.AddSingleton(_ => new ServiceSynchronisationArrierePlan(intervalle: TimeSpan.FromMinutes(5)));

        // Conditions d'utilisation : acceptation enregistrée dans la base du poste, puis synchronisée (écran après la connexion).
        services.AddSingleton<IServiceConditionsUtilisation, ServiceConditionsUtilisationLocal>();

        return services;
    }
}
