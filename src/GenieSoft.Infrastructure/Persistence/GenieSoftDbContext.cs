using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using GenieSoft.Application.Common.Interfaces;
using GenieSoft.Domain.Common;
using GenieSoft.Domain.Entities;
using GenieSoft.Persistence.Commun;
using Microsoft.EntityFrameworkCore;

namespace GenieSoft.Infrastructure.Persistence;

public sealed class GenieSoftDbContext : DbContext, IContexteSynchronisable
{
    private readonly ICurrentUserService? _utilisateurCourant;

    public GenieSoftDbContext(DbContextOptions<GenieSoftDbContext> options, ICurrentUserService? utilisateurCourant = null) : base(options)
    {
        _utilisateurCourant = utilisateurCourant;
    }

    /// <summary>Travail 10c : l'école du jeton de la requête. Toute requête EF sur une table d'école est filtrée dessus (filtre global
    /// posé dans OnModelCreating). Null hors requête authentifiée (tâches de fond, portes anonymes, migrations) : pas de filtre, comme avant.
    /// La base (RLS, Travail 10d) applique la même règle derrière, pour le SQL brut.</summary>
    public Guid? EcoleCourante => _utilisateurCourant?.EtablissementId;

    /// <summary>Voir IContexteSynchronisable / RAPPORT.md §83 — alimentée par
    /// EfUnitOfWork juste après que PousserChangementsHandler fait passer une
    /// entité par FusionChampsHelper, puis vidée une fois la sauvegarde
    /// correspondante terminée.</summary>
    // ReferenceEqualityComparer explicite : EntiteBase n'a pas aujourd'hui de Equals/GetHashCode
    // propres, donc HashSet<EntiteBase> compare déjà par référence par défaut — mais le rendre
    // explicite protège contre une future Equals par Id sur EntiteBase, qui romprait sinon
    // silencieusement l'exemption précise d'HorodatageChampsInterceptor (RAPPORT.md §83).
    public ISet<EntiteBase> EntitesSynchroniseesEnCours { get; } = new HashSet<EntiteBase>(ReferenceEqualityComparer.Instance);

    public DbSet<Pays> Pays => Set<Pays>();
    public DbSet<Etablissement> Etablissements => Set<Etablissement>();
    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UtilisateurRole> UtilisateurRoles => Set<UtilisateurRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<JournalAudit> JournauxAudit => Set<JournalAudit>();
    public DbSet<AnneeScolaire> AnneesScolaires => Set<AnneeScolaire>();
    public DbSet<TypeFiliere> TypesFilieres => Set<TypeFiliere>();
    public DbSet<Filiere> Filieres => Set<Filiere>();
    public DbSet<StatutEnseignant> StatutsEnseignants => Set<StatutEnseignant>();
    public DbSet<Enseignant> Enseignants => Set<Enseignant>();
    public DbSet<DocumentEnseignant> DocumentsEnseignant => Set<DocumentEnseignant>();
    public DbSet<Matiere> Matieres => Set<Matiere>();
    public DbSet<NiveauClasse> NiveauxClasses => Set<NiveauClasse>();
    public DbSet<Classe> Classes => Set<Classe>();
    public DbSet<AffectationEnseignant> AffectationsEnseignants => Set<AffectationEnseignant>();
    public DbSet<EnseignantMatiere> EnseignantsMatieres => Set<EnseignantMatiere>();
    public DbSet<EtablissementCycleActif> EtablissementsCyclesActifs => Set<EtablissementCycleActif>();
    public DbSet<EtablissementTypeEnseignementActif> EtablissementsTypesEnseignementActifs => Set<EtablissementTypeEnseignementActif>();
    public DbSet<StatutEleve> StatutsEleves => Set<StatutEleve>();
    public DbSet<Eleve> Eleves => Set<Eleve>();
    public DbSet<Inscription> Inscriptions => Set<Inscription>();
    public DbSet<PeriodeNotation> PeriodesNotation => Set<PeriodeNotation>();
    public DbSet<CoefficientMatiere> CoefficientsMatiere => Set<CoefficientMatiere>();
    public DbSet<BaremeNotation> BaremesNotation => Set<BaremeNotation>();
    public DbSet<TypeEvaluation> TypesEvaluation => Set<TypeEvaluation>();
    public DbSet<Evaluation> Evaluations => Set<Evaluation>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<JournalAuditNotes> JournalAuditNotes => Set<JournalAuditNotes>();
    public DbSet<Tuteur> Tuteurs => Set<Tuteur>();
    public DbSet<EleveTuteur> ElevesTuteurs => Set<EleveTuteur>();
    public DbSet<TypeDocument> TypesDocument => Set<TypeDocument>();
    public DbSet<DocumentEleve> DocumentsEleve => Set<DocumentEleve>();
    public DbSet<HistoriqueScolaire> HistoriquesScolaires => Set<HistoriqueScolaire>();
    public DbSet<HistoriqueStatutEleve> HistoriquesStatutsEleves => Set<HistoriqueStatutEleve>();
    public DbSet<MotifAbsence> MotifsAbsence => Set<MotifAbsence>();
    public DbSet<Presence> Presences => Set<Presence>();
    public DbSet<HistoriquePresence> HistoriquesPresence => Set<HistoriquePresence>();
    public DbSet<AutorisationSortie> AutorisationsSortie => Set<AutorisationSortie>();
    public DbSet<AlerteAbsence> AlertesAbsence => Set<AlerteAbsence>();
    public DbSet<AcceptationConditions> AcceptationsConditions => Set<AcceptationConditions>();
    public DbSet<TypeIncident> TypesIncident => Set<TypeIncident>();
    public DbSet<IncidentDisciplinaire> IncidentsDisciplinaires => Set<IncidentDisciplinaire>();
    public DbSet<TypeSanction> TypesSanction => Set<TypeSanction>();
    public DbSet<Sanction> Sanctions => Set<Sanction>();
    public DbSet<SynthesePeriodeEleve> SynthesesPeriodeEleve => Set<SynthesePeriodeEleve>();
    public DbSet<TypeFrais> TypesFrais => Set<TypeFrais>();
    public DbSet<PeriodeFrais> PeriodesFrais => Set<PeriodeFrais>();
    public DbSet<ModePaiement> ModesPaiement => Set<ModePaiement>();
    public DbSet<Echeancier> Echeanciers => Set<Echeancier>();
    public DbSet<GrilleTarifaire> GrillesTarifaires => Set<GrilleTarifaire>();
    public DbSet<Recu> Recus => Set<Recu>();
    public DbSet<Paiement> Paiements => Set<Paiement>();
    public DbSet<CategorieDepense> CategoriesDepense => Set<CategorieDepense>();
    public DbSet<Depense> Depenses => Set<Depense>();
    public DbSet<RemunerationEnseignant> RemunerationsEnseignants => Set<RemunerationEnseignant>();
    public DbSet<GabaritBulletin> GabaritsBulletin => Set<GabaritBulletin>();
    public DbSet<Bulletin> Bulletins => Set<Bulletin>();
    public DbSet<LigneBulletin> LignesBulletin => Set<LigneBulletin>();
    public DbSet<SyntheseBulletin> SynthesesBulletin => Set<SyntheseBulletin>();
    public DbSet<AppreciationMatiere> AppreciationsMatiere => Set<AppreciationMatiere>();
    public DbSet<DecisionConseilClasse> DecisionsConseilClasse => Set<DecisionConseilClasse>();
    public DbSet<CarteScolaire> CartesScolaires => Set<CarteScolaire>();
    public DbSet<VisuelOfficiel> VisuelsOfficiels => Set<VisuelOfficiel>();
    public DbSet<PhotoEleve> PhotosEleves => Set<PhotoEleve>();
    public DbSet<Remboursement> Remboursements => Set<Remboursement>();
    public DbSet<EcheanceFrais> EcheancesFrais => Set<EcheanceFrais>();
    public DbSet<ClasseExclueFrais> ClassesExcluesFrais => Set<ClasseExclueFrais>();
    public DbSet<SyntheseFinanciereEleve> SynthesesFinancieresEleve => Set<SyntheseFinanciereEleve>();
    public DbSet<SessionExamen> SessionsExamen => Set<SessionExamen>();
    public DbSet<CandidatExamen> CandidatsExamen => Set<CandidatExamen>();
    public DbSet<Appareil> Appareils => Set<Appareil>();
    public DbSet<JournalSynchronisation> JournauxSynchronisation => Set<JournalSynchronisation>();
    public DbSet<JournalConflit> JournauxConflit => Set<JournalConflit>();
    public DbSet<CreneauEdt> CreneauxEdt => Set<CreneauEdt>();
    public DbSet<PeriodeEdt> PeriodesEdt => Set<PeriodeEdt>();
    public DbSet<Stage> Stages => Set<Stage>();
    public DbSet<DocumentGenere> DocumentsGeneres => Set<DocumentGenere>();
    public DbSet<ChangementServeur> ChangementsServeur => Set<ChangementServeur>();
    public DbSet<CodeSecours> CodesSecours => Set<CodeSecours>();
    public DbSet<CodeRattachementEtablissement> CodesRattachement => Set<CodeRattachementEtablissement>();
    public DbSet<PlageMatricule> PlagesMatricule => Set<PlageMatricule>();

    /// <summary>Les 4 propriétés de synchronisation ajoutées à EntiteBase
    /// (voir la feuille de route de synchronisation offline-first, étape 1).</summary>
    private static readonly string[] ProprietesSynchronisation =
    [
        nameof(GenieSoft.Domain.Common.EntiteBase.EstSupprime),
        nameof(GenieSoft.Domain.Common.EntiteBase.SupprimeLe),
        nameof(GenieSoft.Domain.Common.EntiteBase.SupprimeParId),
        nameof(GenieSoft.Domain.Common.EntiteBase.HorodatagesChamps),
    ];

    /// <summary>Entités avec un archivage (EstSupprime) réel mais SANS rejoindre le moteur de
    /// synchronisation offline-first — contrairement à EntitesSynchronisables, cette liste n'a
    /// aucun effet sur PousserChangements/TirerChangements/MoteurSynchronisation. Ajoutée le
    /// 2026-09-21 (refonte Paramètres) pour des listes de référence légères : seul EstSupprime
    /// est mappé, pas SupprimeLe/SupprimeParId/HorodatagesChamps (pas besoin de cette traçabilité
    /// fine pour de simples données de référence) — rejoindre EntitesSynchronisables aurait engagé
    /// bien plus que l'archivage. PeriodeNotation et TypeEvaluation, qui figuraient initialement
    /// ici, ont rejoint EntitesSynchronisables lors de la fusion avec le chantier de généralisation
    /// de la synchronisation (2026-09-22) — cette classe de leur boucle de configuration
    /// (OnModelCreating) les court-circuite déjà avant d'atteindre ce tableau, mais les laisser
    /// listés ici en plus aurait été trompeur. Stage, qui figurait initialement
    /// ici (module Gestion des stages, 2026-09-21), a rejoint EntitesSynchronisables
    /// lors du chantier de résistance au hors-ligne (2026-09-23) — la décision
    /// initiale de l'exclure a été revue, la traçabilité fine de la synchro lui
    /// est désormais nécessaire comme au reste du dossier élève. GrilleTarifaire,
    /// dernière occupante de cette liste, l'a quittée à son tour (Tâche 6, même
    /// chantier, 2026-09-27) pour la même raison. Le tableau est donc VIDE
    /// aujourd'hui : conservé tel quel (plutôt que supprimé avec le mécanisme
    /// qui le consomme dans OnModelCreating ci-dessous) au cas où une future
    /// entité de référence légère aurait besoin du même compromis — archivage
    /// simple sans la traçabilité fine du moteur de synchronisation.</summary>
    private static readonly Type[] EntitesArchivablesSansSynchronisation =
    [
    ];

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GenieSoftDbContext).Assembly);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GenieSoft.Persistence.Commun.Configurations.EleveConfiguration).Assembly);

        // Portée de la synchronisation limitée aux entités listées dans
        // EntitesSynchronisables (étape 5 : Eleve + les 5 entités
        // d'authentification ; étape 6 : le reste). Par convention EF, les 4
        // propriétés de synchronisation d'EntiteBase seraient sinon mappées
        // sur les ~50 autres entités qui en héritent, et casseraient les
        // seeds HasData existants (colonne requise sans valeur fournie).
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (GenieSoft.Domain.Common.EntitesSynchronisables.ObtenirType(entityType.ClrType.Name.ToLowerInvariant()) == entityType.ClrType)
            {
                continue;
            }

            if (!typeof(GenieSoft.Domain.Common.EntiteBase).IsAssignableFrom(entityType.ClrType))
            {
                continue;
            }

            // Ignore les 4 propriétés partout, SAUF EstSupprime pour les entités
            // archivables-sans-synchronisation (mappée directement par leur propre
            // IEntityTypeConfiguration, voir PeriodeNotationConfiguration et consorts).
            var proprietesAIgnorer = EntitesArchivablesSansSynchronisation.Contains(entityType.ClrType)
                ? ProprietesSynchronisation.Where(p => p != nameof(GenieSoft.Domain.Common.EntiteBase.EstSupprime))
                : ProprietesSynchronisation;

            foreach (var propriete in proprietesAIgnorer)
            {
                modelBuilder.Entity(entityType.ClrType).Ignore(propriete);
            }
        }

        AppliquerFiltreEcole(modelBuilder);

        base.OnModelCreating(modelBuilder);
    }

    /// <summary>Travail 10c : e => EcoleCourante == null || e.EtablissementId == EcoleCourante (+ « || e.EtablissementId == null » pour les
    /// lignes système partagées d'une entité hybride). Une donnée d'une autre école est ainsi invisible, même si une requête oublie son filtre.</summary>
    private void AppliquerFiltreEcole(ModelBuilder modelBuilder)
    {
        foreach (var type in modelBuilder.Model.GetEntityTypes().Where(t => t.BaseType is null && !t.IsOwned()).Select(t => t.ClrType).ToList())
        {
            var hybride = typeof(IEntiteHybrideEtablissement).IsAssignableFrom(type);
            if (!hybride && !typeof(EntiteEtablissement).IsAssignableFrom(type)) continue;

            var e = Expression.Parameter(type, "e");
            var ecole = Expression.Property(Expression.Constant(this), nameof(EcoleCourante));
            var colonne = Expression.Convert(Expression.Property(e, type.GetProperty("EtablissementId")!), typeof(Guid?));
            Expression corps = Expression.OrElse(Expression.Equal(ecole, Expression.Constant(null, typeof(Guid?))), Expression.Equal(colonne, ecole));
            if (hybride) corps = Expression.OrElse(corps, Expression.Equal(colonne, Expression.Constant(null, typeof(Guid?))));
            modelBuilder.Entity(type).HasQueryFilter(Expression.Lambda(corps, e));
        }
    }
}
