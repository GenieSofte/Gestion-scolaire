using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    private static readonly DateTime DateSeed = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.ToTable("role_permission");
        builder.HasKey(rp => rp.Id);
        builder.Property(rp => rp.Id).HasColumnName("role_permission_id");
        builder.Property(rp => rp.RoleId).HasColumnName("role_id").IsRequired();
        builder.Property(rp => rp.PermissionId).HasColumnName("permission_id").IsRequired();
        builder.Property(rp => rp.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(rp => rp.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(rp => rp.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(rp => new { rp.RoleId, rp.PermissionId }).IsUnique();
        builder.HasOne<Role>().WithMany().HasForeignKey(rp => rp.RoleId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Permission>().WithMany().HasForeignKey(rp => rp.PermissionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(rp => rp.EtablissementId).OnDelete(DeleteBehavior.Restrict);

        var permissionIds = new[]
        {
            PermissionConfiguration.IdUtilisateurConsulter,
            PermissionConfiguration.IdUtilisateurCreer,
            PermissionConfiguration.IdUtilisateurModifier,
            PermissionConfiguration.IdUtilisateurDesactiver,
            PermissionConfiguration.IdEtablissementConsulter,
            PermissionConfiguration.IdEtablissementModifier,
            PermissionConfiguration.IdAnneeScolaireConsulter,
            PermissionConfiguration.IdAnneeScolaireCreer,
            PermissionConfiguration.IdTypeFiliereConsulter,
            PermissionConfiguration.IdTypeFiliereCreer,
            PermissionConfiguration.IdFiliereConsulter,
            PermissionConfiguration.IdFiliereCreer,
            PermissionConfiguration.IdStatutEnseignantConsulter,
            PermissionConfiguration.IdStatutEnseignantCreer,
            PermissionConfiguration.IdEnseignantConsulter,
            PermissionConfiguration.IdEnseignantCreer,
            PermissionConfiguration.IdMatiereConsulter,
            PermissionConfiguration.IdMatiereCreer,
            PermissionConfiguration.IdNiveauClasseConsulter,
            PermissionConfiguration.IdNiveauClasseCreer,
            PermissionConfiguration.IdClasseConsulter,
            PermissionConfiguration.IdClasseCreer,
            PermissionConfiguration.IdAffectationEnseignantConsulter,
            PermissionConfiguration.IdAffectationEnseignantCreer,
            PermissionConfiguration.IdEtablissementCycleConsulter,
            PermissionConfiguration.IdEtablissementCycleCreer,
            PermissionConfiguration.IdStatutEleveConsulter,
            PermissionConfiguration.IdStatutEleveCreer,
            PermissionConfiguration.IdEleveConsulter,
            PermissionConfiguration.IdEleveCreer,
            PermissionConfiguration.IdInscriptionConsulter,
            PermissionConfiguration.IdInscriptionCreer,
            PermissionConfiguration.IdPeriodeNotationConsulter,
            PermissionConfiguration.IdPeriodeNotationCreer,
            PermissionConfiguration.IdCoefficientMatiereConsulter,
            PermissionConfiguration.IdCoefficientMatiereCreer,
            PermissionConfiguration.IdBaremeNotationConsulter,
            PermissionConfiguration.IdBaremeNotationCreer,
            PermissionConfiguration.IdTypeEvaluationConsulter,
            PermissionConfiguration.IdTypeEvaluationCreer,
            PermissionConfiguration.IdEvaluationConsulter,
            PermissionConfiguration.IdEvaluationCreer,
            PermissionConfiguration.IdEvaluationSoumettre,
            PermissionConfiguration.IdEvaluationValider,
            PermissionConfiguration.IdNoteConsulter,
            PermissionConfiguration.IdNoteCreer,
            PermissionConfiguration.IdNoteModifier,
            PermissionConfiguration.IdTuteurConsulter,
            PermissionConfiguration.IdTuteurCreer,
            PermissionConfiguration.IdEleveTuteurConsulter,
            PermissionConfiguration.IdEleveTuteurCreer,
            PermissionConfiguration.IdTypeDocumentConsulter,
            PermissionConfiguration.IdTypeDocumentCreer,
            PermissionConfiguration.IdDocumentEleveConsulter,
            PermissionConfiguration.IdDocumentEleveCreer,
            PermissionConfiguration.IdHistoriqueScolaireConsulter,
            PermissionConfiguration.IdHistoriqueScolaireCreer,
            PermissionConfiguration.IdEleveChangerStatut,
            PermissionConfiguration.IdHistoriqueStatutEleveConsulter,
            PermissionConfiguration.IdMotifAbsenceConsulter,
            PermissionConfiguration.IdMotifAbsenceCreer,
            PermissionConfiguration.IdPresenceConsulter,
            PermissionConfiguration.IdPresenceCreer,
            PermissionConfiguration.IdPresenceJustifier,
            PermissionConfiguration.IdAutorisationSortieConsulter,
            PermissionConfiguration.IdAutorisationSortieCreer,
            PermissionConfiguration.IdAutorisationSortieChangerStatut,
            PermissionConfiguration.IdAlerteAbsenceConsulter,
            PermissionConfiguration.IdAlerteAbsenceCreer,
            PermissionConfiguration.IdAlerteAbsenceChangerStatut,
            PermissionConfiguration.IdTypeIncidentConsulter,
            PermissionConfiguration.IdTypeIncidentCreer,
            PermissionConfiguration.IdIncidentDisciplinaireConsulter,
            PermissionConfiguration.IdIncidentDisciplinaireCreer,
            PermissionConfiguration.IdIncidentDisciplinaireChangerStatut,
            PermissionConfiguration.IdTypeSanctionConsulter,
            PermissionConfiguration.IdTypeSanctionCreer,
            PermissionConfiguration.IdSanctionConsulter,
            PermissionConfiguration.IdSanctionCreer,
            PermissionConfiguration.IdSanctionChangerStatut,
            PermissionConfiguration.IdSynthesePeriodeGenerer,
            PermissionConfiguration.IdSynthesePeriodeConsulter,
            PermissionConfiguration.IdTypeFraisConsulter,
            PermissionConfiguration.IdTypeFraisCreer,
            PermissionConfiguration.IdPeriodeFraisConsulter,
            PermissionConfiguration.IdPeriodeFraisCreer,
            PermissionConfiguration.IdModePaiementConsulter,
            PermissionConfiguration.IdModePaiementCreer,
            PermissionConfiguration.IdEcheancierConsulter,
            PermissionConfiguration.IdEcheancierCreer,
            PermissionConfiguration.IdPaiementConsulter,
            PermissionConfiguration.IdPaiementCreer,
            PermissionConfiguration.IdRecuConsulter,
            PermissionConfiguration.IdRecuAnnuler,
            PermissionConfiguration.IdSyntheseFinanciereConsulter,
            PermissionConfiguration.IdGabaritBulletinConsulter,
            PermissionConfiguration.IdGabaritBulletinCreer,
            PermissionConfiguration.IdBulletinGenerer,
            PermissionConfiguration.IdBulletinPublier,
            PermissionConfiguration.IdBulletinConsulter,
            PermissionConfiguration.IdAppareilConsulter,
            PermissionConfiguration.IdAppareilCreer,
            PermissionConfiguration.IdJournalSynchronisationConsulter,
            PermissionConfiguration.IdJournalSynchronisationCommencer,
            PermissionConfiguration.IdJournalSynchronisationTerminer,
            PermissionConfiguration.IdJournalConflitConsulter,
            PermissionConfiguration.IdJournalConflitCreer,
            PermissionConfiguration.IdJournalConflitChangerStatut,
            PermissionConfiguration.IdCreneauEdtConsulter,
            PermissionConfiguration.IdCreneauEdtCreer,
            PermissionConfiguration.IdCreneauEdtModifier,
            PermissionConfiguration.IdDocumentGenereConsulter,
            PermissionConfiguration.IdDocumentGenereCreer,
            PermissionConfiguration.IdSynchronisationPousser,
            PermissionConfiguration.IdSynchronisationTirer,
            PermissionConfiguration.IdClasseModifier,
            PermissionConfiguration.IdEnseignantModifier,
            PermissionConfiguration.IdEnseignantDesactiver,
            PermissionConfiguration.IdDocumentEnseignantConsulter,
            PermissionConfiguration.IdDocumentEnseignantCreer,
            PermissionConfiguration.IdMatiereModifier,
            PermissionConfiguration.IdMatiereArchiver,
            PermissionConfiguration.IdEvaluationModifier,
            PermissionConfiguration.IdPresenceModifier,
            PermissionConfiguration.IdSessionExamenConsulter,
            PermissionConfiguration.IdSessionExamenCreer,
            PermissionConfiguration.IdSessionExamenTransmettre,
            PermissionConfiguration.IdSessionExamenConvoquer,
            PermissionConfiguration.IdCandidatExamenEnregistrerResultat,
            PermissionConfiguration.IdEtablissementTypeEnseignementConsulter,
            PermissionConfiguration.IdEtablissementTypeEnseignementCreer,
            PermissionConfiguration.IdGrilleTarifaireConsulter,
            PermissionConfiguration.IdGrilleTarifaireCreer,
            PermissionConfiguration.IdJournalAuditConsulter,
            PermissionConfiguration.IdEleveModifier,
            PermissionConfiguration.IdAnneeScolaireModifier,
            PermissionConfiguration.IdAnneeScolaireArchiver,
            PermissionConfiguration.IdPeriodeNotationModifier,
            PermissionConfiguration.IdPeriodeNotationArchiver,
            PermissionConfiguration.IdNiveauClasseModifier,
            PermissionConfiguration.IdNiveauClasseArchiver,
            PermissionConfiguration.IdTypeEvaluationModifier,
            PermissionConfiguration.IdTypeEvaluationArchiver,
            PermissionConfiguration.IdFiliereModifier,
            PermissionConfiguration.IdFiliereArchiver,
            PermissionConfiguration.IdGrilleTarifaireModifier,
            PermissionConfiguration.IdGrilleTarifaireArchiver,
            PermissionConfiguration.IdStageConsulter,
            PermissionConfiguration.IdStageCreer,
            PermissionConfiguration.IdStageModifier,
            PermissionConfiguration.IdStageArchiver,
            PermissionConfiguration.IdTypeFraisArchiver,
            PermissionConfiguration.IdPeriodeFraisArchiver,
            PermissionConfiguration.IdModePaiementArchiver,
            PermissionConfiguration.IdCategorieDepenseConsulter,
            PermissionConfiguration.IdCategorieDepenseCreer,
            PermissionConfiguration.IdCategorieDepenseArchiver,
            PermissionConfiguration.IdDepenseConsulter,
            PermissionConfiguration.IdDepenseCreer,
            PermissionConfiguration.IdDepenseAnnuler,
            PermissionConfiguration.IdDocumentGenereSupprimer,
            PermissionConfiguration.IdRoleConsulter,
            PermissionConfiguration.IdEcheancierModifier,
            // Ajoutée le 2026-10-19 (Point 3.2 de l'audit) : "creneau_edt.archiver" était posée par
            // [RequierPermission] sur CreneauxEdtController depuis le début mais n'avait JAMAIS été
            // seedée ni accordée à aucun rôle — personne, pas même l'Administrateur, ne pouvait
            // archiver un créneau. Ajoutée EN DERNIER (jamais insérée au milieu : l'index de chaque
            // élément de ce tableau dérive le Guid de sa ligne role_permission ci-dessous — un insert
            // au milieu décalerait tous les index suivants et régénérerait leurs Guids).
            PermissionConfiguration.IdCreneauEdtArchiver,
            // Ajoutée le 2026-10-19 (Point 7.5 de l'audit, mécanisme transverse Archiver/Réactiver) :
            // Classe n'avait jusqu'ici aucune commande Archiver/Réactiver du tout. Même permission
            // pour les deux actions (ArchiverClasseCommand/ReactiverClasseCommand) — voir leur
            // commentaire. Toujours en dernier, pour la même raison que ci-dessus.
            PermissionConfiguration.IdClasseArchiver,
            // Carte scolaire (RAPPORT.md §127.6-E, lot 2), toujours en dernier.
            PermissionConfiguration.IdCarteScolaireEmettre,
            PermissionConfiguration.IdCarteScolaireRemplacer,
            // Signature et cachet (RAPPORT.md §127.5, lot 4) : la direction seule, toujours en dernier.
            PermissionConfiguration.IdEtablissementSignatureGerer,
            // Absence justifiée hors délai (RAPPORT.md §138) : la direction seule, toujours en dernier.
            PermissionConfiguration.IdPresenceJustifierHorsDelai,
            // Finances, Travail 1b, toujours en dernier.
            PermissionConfiguration.IdFraisReduire,
            PermissionConfiguration.IdFraisAnnuler,
            PermissionConfiguration.IdFraisRembourser,
            // Finances, Travail 2 : paramétrage des frais, toujours en dernier.
            PermissionConfiguration.IdFraisParametrer,
            // Changement de classe (RAPPORT.md §223), toujours en dernier.
            PermissionConfiguration.IdInscriptionChangerClasse
        };

        builder.HasData(permissionIds.Select((permissionId, index) => new
        {
            Id = Guid.Parse($"00000000-0000-0000-0004-{index + 1:000000000000}"),
            RoleId = RoleConfiguration.IdRoleAdministrateur,
            PermissionId = permissionId,
            EtablissementId = (Guid?)null,
            DateCreation = DateSeed,
            DateModification = (DateTime?)null,
            EstSupprime = false,
            SupprimeLe = (DateTime?)null,
            SupprimeParId = (Guid?)null,
            HorodatagesChamps = "{}"
        }));

        // 4 rôles système ajoutés (audit RBAC, 2026-10-07) : bundles pensés par métier scolaire réel
        // (voir RAPPORT.md) plutôt qu'un constructeur de permissions à la carte. Chaque bundle utilise
        // sa propre tranche d'identifiants (10000/20000/30000/40000) pour ne jamais entrer en
        // collision avec les identifiants 1..161 déjà attribués à Administrateur ci-dessus.
        //
        // PermissionsSocleSynchronisation ajoutée à chaque bundle (2026-10-17) : volontairement
        // différée lors de ce premier lot RBAC ("élargir aux autres rôles explicitement différé"),
        // bloquante en usage réel — un compte Comptable (et tout autre rôle non-Administrateur)
        // échouait systématiquement à synchroniser ("403 Forbidden"), avec un effet de bord grave :
        // dans l'attente de cette correction, l'application se repliait sur une revalidation de
        // permission insuffisante côté serveur pour le push générique (voir PousserChangementsHandler),
        // un compte sans ces permissions ne pouvait tout simplement jamais atteindre ce chemin. Ce
        // sont des permissions "socle" nécessaires au fonctionnement hors-ligne pour N'IMPORTE QUEL
        // compte connecté, pas une permission métier à doser par rôle — accordées identiquement aux 4
        // bundles plutôt que réparties différemment.
        builder.HasData(ConstruireAttributions(RoleConfiguration.IdRoleEnseignant, [.. PermissionsEnseignant, .. PermissionsSocleSynchronisation], 10000));
        builder.HasData(ConstruireAttributions(RoleConfiguration.IdRoleSecretariat, [.. PermissionsSecretariat, .. PermissionsSocleSynchronisation], 20000));
        builder.HasData(ConstruireAttributions(RoleConfiguration.IdRoleComptable, [.. PermissionsComptable, .. PermissionsSocleSynchronisation], 30000));
        builder.HasData(ConstruireAttributions(RoleConfiguration.IdRoleVieScolaire, [.. PermissionsVieScolaire, .. PermissionsSocleSynchronisation], 40000));

        // Carte scolaire (RAPPORT.md §127.6-E, lot 2) : le secrétariat établit et remplace les cartes. Tranche à part (20500) : ajouter ces
        // droits à PermissionsSecretariat décalerait l'index, donc l'identifiant, de toutes les lignes du socle qui le suivent.
        builder.HasData(ConstruireAttributions(
            RoleConfiguration.IdRoleSecretariat, [PermissionConfiguration.IdCarteScolaireEmettre, PermissionConfiguration.IdCarteScolaireRemplacer], 20500));

        // Comptable (RAPPORT.md §148) : consultation des fiches enseignants et des tuteurs (relance d'un impayé). Tranche à part (30500),
        // même raison que la carte scolaire ci-dessus.
        builder.HasData(ConstruireAttributions(
            RoleConfiguration.IdRoleComptable,
            [PermissionConfiguration.IdEnseignantConsulter, PermissionConfiguration.IdTuteurConsulter, PermissionConfiguration.IdEleveTuteurConsulter], 30500));

        // Finances, Travail 1b : la comptabilité réduit, annule et rembourse un frais. Tranche à part (30600), même raison.
        builder.HasData(ConstruireAttributions(
            RoleConfiguration.IdRoleComptable,
            [PermissionConfiguration.IdFraisReduire, PermissionConfiguration.IdFraisAnnuler, PermissionConfiguration.IdFraisRembourser,
             PermissionConfiguration.IdFraisParametrer], 30600));

        // Changement de classe (RAPPORT.md §223) : le secrétariat, qui inscrit. Tranche à part (20600), même raison que la carte scolaire.
        builder.HasData(ConstruireAttributions(RoleConfiguration.IdRoleSecretariat, [PermissionConfiguration.IdInscriptionChangerClasse], 20600));
    }

    /// <summary>Socle commun aux 4 bundles ci-dessous — voir le commentaire au site d'appel.</summary>
    private static readonly Guid[] PermissionsSocleSynchronisation =
    [
        PermissionConfiguration.IdSynchronisationPousser,
        PermissionConfiguration.IdSynchronisationTirer,
        PermissionConfiguration.IdAppareilConsulter,
        PermissionConfiguration.IdAppareilCreer,
        PermissionConfiguration.IdJournalSynchronisationConsulter,
        PermissionConfiguration.IdJournalSynchronisationCommencer,
        PermissionConfiguration.IdJournalSynchronisationTerminer,
    ];

    /// <summary>Enseignant : ses propres classes — notes/évaluations, présences, consultation des
    /// bulletins, documents qu'il émet, et les signaux de vie scolaire de premier niveau (autorisation
    /// de sortie, alerte d'absence, incident) qu'un enseignant déclenche réellement en classe.</summary>
    private static readonly Guid[] PermissionsEnseignant =
    [
        PermissionConfiguration.IdEleveConsulter,
        PermissionConfiguration.IdClasseConsulter,
        PermissionConfiguration.IdInscriptionConsulter,
        PermissionConfiguration.IdMatiereConsulter,
        PermissionConfiguration.IdEvaluationConsulter,
        PermissionConfiguration.IdEvaluationCreer,
        PermissionConfiguration.IdEvaluationModifier,
        PermissionConfiguration.IdEvaluationSoumettre,
        PermissionConfiguration.IdNoteConsulter,
        PermissionConfiguration.IdNoteCreer,
        PermissionConfiguration.IdNoteModifier,
        PermissionConfiguration.IdTypeEvaluationConsulter,
        PermissionConfiguration.IdBaremeNotationConsulter,
        PermissionConfiguration.IdCoefficientMatiereConsulter,
        PermissionConfiguration.IdPresenceConsulter,
        PermissionConfiguration.IdPresenceCreer,
        PermissionConfiguration.IdPresenceModifier,
        PermissionConfiguration.IdPresenceJustifier,
        PermissionConfiguration.IdMotifAbsenceConsulter,
        PermissionConfiguration.IdBulletinConsulter,
        PermissionConfiguration.IdPeriodeNotationConsulter,
        PermissionConfiguration.IdCreneauEdtConsulter,
        PermissionConfiguration.IdAffectationEnseignantConsulter,
        PermissionConfiguration.IdDocumentEnseignantConsulter,
        PermissionConfiguration.IdDocumentEnseignantCreer,
        PermissionConfiguration.IdAutorisationSortieConsulter,
        PermissionConfiguration.IdAutorisationSortieCreer,
        PermissionConfiguration.IdAlerteAbsenceConsulter,
        PermissionConfiguration.IdAlerteAbsenceCreer,
        PermissionConfiguration.IdIncidentDisciplinaireConsulter,
        PermissionConfiguration.IdIncidentDisciplinaireCreer,
        PermissionConfiguration.IdTypeIncidentConsulter,
        PermissionConfiguration.IdSessionExamenConsulter,
        PermissionConfiguration.IdCandidatExamenEnregistrerResultat,
    ];

    /// <summary>Secrétariat / Scolarité : admissions, dossiers élèves, documents administratifs —
    /// jamais les finances ni les notes.</summary>
    private static readonly Guid[] PermissionsSecretariat =
    [
        PermissionConfiguration.IdEleveConsulter,
        PermissionConfiguration.IdEleveCreer,
        PermissionConfiguration.IdEleveModifier,
        PermissionConfiguration.IdEleveChangerStatut,
        PermissionConfiguration.IdStatutEleveConsulter,
        PermissionConfiguration.IdInscriptionConsulter,
        PermissionConfiguration.IdInscriptionCreer,
        PermissionConfiguration.IdClasseConsulter,
        PermissionConfiguration.IdTuteurConsulter,
        PermissionConfiguration.IdTuteurCreer,
        PermissionConfiguration.IdEleveTuteurConsulter,
        PermissionConfiguration.IdEleveTuteurCreer,
        PermissionConfiguration.IdDocumentEleveConsulter,
        PermissionConfiguration.IdDocumentEleveCreer,
        PermissionConfiguration.IdTypeDocumentConsulter,
        PermissionConfiguration.IdDocumentGenereConsulter,
        PermissionConfiguration.IdDocumentGenereCreer,
        PermissionConfiguration.IdDocumentGenereSupprimer,
        PermissionConfiguration.IdHistoriqueScolaireConsulter,
        PermissionConfiguration.IdHistoriqueScolaireCreer,
        PermissionConfiguration.IdHistoriqueStatutEleveConsulter,
        PermissionConfiguration.IdAutorisationSortieConsulter,
        PermissionConfiguration.IdAutorisationSortieCreer,
        PermissionConfiguration.IdAutorisationSortieChangerStatut,
        PermissionConfiguration.IdAnneeScolaireConsulter,
        PermissionConfiguration.IdPeriodeNotationConsulter,
        PermissionConfiguration.IdBulletinConsulter,
        PermissionConfiguration.IdStageConsulter,
        PermissionConfiguration.IdStageCreer,
        PermissionConfiguration.IdStageModifier,
    ];

    /// <summary>Comptable / Finances : tout ce qui touche à l'argent qui rentre et qui sort — jamais
    /// les dossiers pédagogiques (note/évaluation/présence).</summary>
    private static readonly Guid[] PermissionsComptable =
    [
        PermissionConfiguration.IdEleveConsulter,
        PermissionConfiguration.IdClasseConsulter,
        PermissionConfiguration.IdTypeFraisConsulter,
        PermissionConfiguration.IdTypeFraisCreer,
        PermissionConfiguration.IdTypeFraisArchiver,
        PermissionConfiguration.IdPeriodeFraisConsulter,
        PermissionConfiguration.IdPeriodeFraisCreer,
        PermissionConfiguration.IdPeriodeFraisArchiver,
        PermissionConfiguration.IdModePaiementConsulter,
        PermissionConfiguration.IdModePaiementCreer,
        PermissionConfiguration.IdModePaiementArchiver,
        PermissionConfiguration.IdEcheancierConsulter,
        PermissionConfiguration.IdEcheancierCreer,
        PermissionConfiguration.IdPaiementConsulter,
        PermissionConfiguration.IdPaiementCreer,
        PermissionConfiguration.IdRecuConsulter,
        PermissionConfiguration.IdRecuAnnuler,
        PermissionConfiguration.IdSyntheseFinanciereConsulter,
        PermissionConfiguration.IdCategorieDepenseConsulter,
        PermissionConfiguration.IdCategorieDepenseCreer,
        PermissionConfiguration.IdCategorieDepenseArchiver,
        PermissionConfiguration.IdDepenseConsulter,
        PermissionConfiguration.IdDepenseCreer,
        PermissionConfiguration.IdDepenseAnnuler,
        PermissionConfiguration.IdGrilleTarifaireConsulter,
        PermissionConfiguration.IdGrilleTarifaireCreer,
        PermissionConfiguration.IdGrilleTarifaireModifier,
        PermissionConfiguration.IdGrilleTarifaireArchiver,
        PermissionConfiguration.IdEcheancierModifier,
    ];

    /// <summary>Vie scolaire / Surveillance : présences, absences, autorisations de sortie, discipline
    /// — jamais les notes ni les finances.</summary>
    private static readonly Guid[] PermissionsVieScolaire =
    [
        PermissionConfiguration.IdEleveConsulter,
        PermissionConfiguration.IdClasseConsulter,
        PermissionConfiguration.IdPresenceConsulter,
        PermissionConfiguration.IdPresenceCreer,
        PermissionConfiguration.IdPresenceModifier,
        PermissionConfiguration.IdPresenceJustifier,
        PermissionConfiguration.IdMotifAbsenceConsulter,
        PermissionConfiguration.IdMotifAbsenceCreer,
        PermissionConfiguration.IdAutorisationSortieConsulter,
        PermissionConfiguration.IdAutorisationSortieCreer,
        PermissionConfiguration.IdAutorisationSortieChangerStatut,
        PermissionConfiguration.IdAlerteAbsenceConsulter,
        PermissionConfiguration.IdAlerteAbsenceCreer,
        PermissionConfiguration.IdAlerteAbsenceChangerStatut,
        PermissionConfiguration.IdTypeIncidentConsulter,
        PermissionConfiguration.IdTypeIncidentCreer,
        PermissionConfiguration.IdIncidentDisciplinaireConsulter,
        PermissionConfiguration.IdIncidentDisciplinaireCreer,
        PermissionConfiguration.IdIncidentDisciplinaireChangerStatut,
        PermissionConfiguration.IdTypeSanctionConsulter,
        PermissionConfiguration.IdTypeSanctionCreer,
        PermissionConfiguration.IdSanctionConsulter,
        PermissionConfiguration.IdSanctionCreer,
        PermissionConfiguration.IdSanctionChangerStatut,
    ];

    private static IEnumerable<object> ConstruireAttributions(Guid roleId, Guid[] permissionIds, int baseIndex) =>
        permissionIds.Select((permissionId, index) => new
        {
            Id = Guid.Parse($"00000000-0000-0000-0004-{baseIndex + index + 1:000000000000}"),
            RoleId = roleId,
            PermissionId = permissionId,
            EtablissementId = (Guid?)null,
            DateCreation = DateSeed,
            DateModification = (DateTime?)null,
            EstSupprime = false,
            SupprimeLe = (DateTime?)null,
            SupprimeParId = (Guid?)null,
            HorodatagesChamps = "{}"
        });
}
