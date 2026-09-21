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
            PermissionConfiguration.IdGrilleTarifaireArchiver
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
    }
}
