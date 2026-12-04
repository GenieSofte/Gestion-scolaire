using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Interfaces;
using GenieSoft.Infrastructure.Common;
using GenieSoft.Infrastructure.Persistence;
using GenieSoft.Infrastructure.Persistence.Repositories;
using GenieSoft.Infrastructure.Security;
using GenieSoft.Persistence.Commun;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GenieSoft.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var chaineConnexion = configuration.GetConnectionString("PostgreSql")
            ?? throw new InvalidOperationException("La chaîne de connexion PostgreSql est manquante dans la configuration.");

        services.AddDbContext<GenieSoftDbContext>(options => options
            .UseNpgsql(chaineConnexion)
            .AddInterceptors(new HorodatageChampsInterceptor(), new JournalisationServeurInterceptor(), new EcoleCouranteConnexionInterceptor()));

        services.AddScoped<IPaysRepository, EfPaysRepository>();
        services.AddScoped<EfEtablissementRepository>();
        services.AddScoped<IEtablissementRepository>(sp => sp.GetRequiredService<EfEtablissementRepository>());
        services.AddScoped<IEtablissementsParPaysRepository>(sp => sp.GetRequiredService<EfEtablissementRepository>());
        services.AddScoped<IUtilisateurRepository, EfUtilisateurRepository>();
        services.AddScoped<ICompteurEchecsConnexion, EfCompteurEchecsConnexion>();
        services.AddScoped<ICodeSecoursRepository, EfCodeSecoursRepository>();
        services.AddScoped<ICodeRattachementRepository, EfCodeRattachementRepository>();
        services.AddScoped<IPlageMatriculeRepository, EfPlageMatriculeRepository>();
        services.AddScoped<IRoleRepository, EfRoleRepository>();
        services.AddScoped<IPermissionRepository, EfPermissionRepository>();
        services.AddScoped<IUtilisateurRoleRepository, EfUtilisateurRoleRepository>();
        services.AddScoped<IRolePermissionRepository, EfRolePermissionRepository>();
        services.AddScoped<IJournalAuditRepository, EfJournalAuditRepository>();
        services.AddScoped<IAnneeScolaireRepository, EfAnneeScolaireRepository>();
        services.AddScoped<ITypeFiliereRepository, EfTypeFiliereRepository>();
        services.AddScoped<IFiliereRepository, EfFiliereRepository>();
        services.AddScoped<IStatutEnseignantRepository, EfStatutEnseignantRepository>();
        services.AddScoped<IEnseignantRepository, EfEnseignantRepository>();
        services.AddScoped<IDocumentEnseignantRepository, EfDocumentEnseignantRepository>();
        services.AddSingleton<IStockageDocuments, GenieSoft.Infrastructure.Stockage.StockageDocumentsDisque>(); // Travail 13c
        services.AddScoped<IMatiereRepository, EfMatiereRepository>();
        services.AddScoped<INiveauClasseRepository, EfNiveauClasseRepository>();
        services.AddScoped<IClasseRepository, EfClasseRepository>();
        services.AddScoped<IAffectationEnseignantRepository, EfAffectationEnseignantRepository>();
        services.AddScoped<IEnseignantMatiereRepository, EfEnseignantMatiereRepository>();
        services.AddScoped<IEtablissementCycleActifRepository, EfEtablissementCycleActifRepository>();
        services.AddScoped<IEtablissementTypeEnseignementActifRepository, EfEtablissementTypeEnseignementActifRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IStatutEleveRepository, EfStatutEleveRepository>();
        services.AddScoped<IEleveRepository, EfEleveRepository>();
        services.AddScoped<IInscriptionRepository, EfInscriptionRepository>();
        services.AddScoped<IPeriodeNotationRepository, EfPeriodeNotationRepository>();
        services.AddScoped<ICoefficientMatiereRepository, EfCoefficientMatiereRepository>();
        services.AddScoped<IBaremeNotationRepository, EfBaremeNotationRepository>();
        services.AddScoped<ITypeEvaluationRepository, EfTypeEvaluationRepository>();
        services.AddScoped<IEvaluationRepository, EfEvaluationRepository>();
        services.AddScoped<INoteRepository, EfNoteRepository>();
        services.AddScoped<IJournalAuditNotesRepository, EfJournalAuditNotesRepository>();
        services.AddScoped<ITuteurRepository, EfTuteurRepository>();
        services.AddScoped<IEleveTuteurRepository, EfEleveTuteurRepository>();
        services.AddScoped<ITypeDocumentRepository, EfTypeDocumentRepository>();
        services.AddScoped<IDocumentEleveRepository, EfDocumentEleveRepository>();
        services.AddScoped<IHistoriqueScolaireRepository, EfHistoriqueScolaireRepository>();
        services.AddScoped<IHistoriqueStatutEleveRepository, EfHistoriqueStatutEleveRepository>();
        services.AddScoped<IMotifAbsenceRepository, EfMotifAbsenceRepository>();
        services.AddScoped<IPresenceRepository, EfPresenceRepository>();
        services.AddScoped<IHistoriquePresenceRepository, EfHistoriquePresenceRepository>();
        services.AddScoped<IAutorisationSortieRepository, EfAutorisationSortieRepository>();
        services.AddScoped<IAlerteAbsenceRepository, EfAlerteAbsenceRepository>();
        services.AddScoped<ITypeIncidentRepository, EfTypeIncidentRepository>();
        services.AddScoped<IIncidentDisciplinaireRepository, EfIncidentDisciplinaireRepository>();
        services.AddScoped<ITypeSanctionRepository, EfTypeSanctionRepository>();
        services.AddScoped<ISanctionRepository, EfSanctionRepository>();
        services.AddScoped<ISynthesePeriodeEleveRepository, EfSynthesePeriodeEleveRepository>();
        services.AddScoped<IDecisionConseilClasseRepository, EfDecisionConseilClasseRepository>();
        services.AddScoped<ITypeFraisRepository, EfTypeFraisRepository>();
        services.AddScoped<IPeriodeFraisRepository, EfPeriodeFraisRepository>();
        services.AddScoped<IModePaiementRepository, EfModePaiementRepository>();
        services.AddScoped<IEcheancierRepository, EfEcheancierRepository>();
        services.AddScoped<IGrilleTarifaireRepository, EfGrilleTarifaireRepository>();
        services.AddScoped<IRecuRepository, EfRecuRepository>();
        services.AddScoped<IPaiementRepository, EfPaiementRepository>();
        services.AddScoped<IRemboursementRepository, EfRemboursementRepository>();
        services.AddScoped<GenieSoft.Application.Common.Interfaces.IVerrouEleve, VerrouElevePostgres>();
        services.AddScoped<ICategorieDepenseRepository, EfCategorieDepenseRepository>();
        services.AddScoped<IDepenseRepository, EfDepenseRepository>();
        services.AddScoped<ISyntheseFinanciereEleveRepository, EfSyntheseFinanciereEleveRepository>();
        services.AddScoped<ISessionExamenRepository, EfSessionExamenRepository>();
        services.AddScoped<ICandidatExamenRepository, EfCandidatExamenRepository>();
        services.AddScoped<IGabaritBulletinRepository, EfGabaritBulletinRepository>();
        services.AddScoped<IBulletinRepository, EfBulletinRepository>();
        services.AddScoped<ILigneBulletinRepository, EfLigneBulletinRepository>();
        services.AddScoped<ISyntheseBulletinRepository, EfSyntheseBulletinRepository>();
        services.AddScoped<IAppareilRepository, EfAppareilRepository>();
        services.AddScoped<IJournalSynchronisationRepository, EfJournalSynchronisationRepository>();
        services.AddScoped<IJournalConflitRepository, EfJournalConflitRepository>();
        services.AddScoped<ICreneauEdtRepository, EfCreneauEdtRepository>();
        services.AddScoped<IPeriodeEdtRepository, EfPeriodeEdtRepository>();
        services.AddScoped<IStageRepository, EfStageRepository>();
        services.AddScoped<IDocumentGenereRepository, EfDocumentGenereRepository>();
        services.AddScoped<ICartesScolairesRepository, EfCarteScolaireRepository>();
        services.AddScoped<IVisuelsOfficielsRepository, EfVisuelOfficielRepository>();
        services.AddScoped<IPhotosElevesRepository, EfPhotoEleveRepository>();
        services.AddScoped<IChangementServeurRepository, EfChangementServeurRepository>();
        services.AddScoped<IRegistreEntitesSynchronisables>(sp => new RegistreEntitesSynchronisablesEf(sp.GetRequiredService<GenieSoftDbContext>()));
        services.AddScoped<IControleReferencesEtablissement>(sp => new ControleReferencesEtablissementEf(sp.GetRequiredService<GenieSoftDbContext>()));

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.Section));
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IGenerateurMotDePasse, GenerateurMotDePasse>();
        services.AddScoped<IGenerateurCodesSecours, GenerateurCodesSecours>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

        return services;
    }
}
