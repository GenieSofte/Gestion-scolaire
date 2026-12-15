using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public static readonly Guid IdUtilisateurConsulter = Guid.Parse("00000000-0000-0000-0003-000000000001");
    public static readonly Guid IdUtilisateurCreer = Guid.Parse("00000000-0000-0000-0003-000000000002");
    public static readonly Guid IdUtilisateurModifier = Guid.Parse("00000000-0000-0000-0003-000000000003");
    public static readonly Guid IdUtilisateurDesactiver = Guid.Parse("00000000-0000-0000-0003-000000000004");
    public static readonly Guid IdEtablissementConsulter = Guid.Parse("00000000-0000-0000-0003-000000000005");
    public static readonly Guid IdEtablissementModifier = Guid.Parse("00000000-0000-0000-0003-000000000006");
    public static readonly Guid IdAnneeScolaireConsulter = Guid.Parse("00000000-0000-0000-0003-000000000007");
    public static readonly Guid IdAnneeScolaireCreer = Guid.Parse("00000000-0000-0000-0003-000000000008");
    public static readonly Guid IdTypeFiliereConsulter = Guid.Parse("00000000-0000-0000-0003-000000000009");
    public static readonly Guid IdTypeFiliereCreer = Guid.Parse("00000000-0000-0000-0003-000000000010");
    public static readonly Guid IdFiliereConsulter = Guid.Parse("00000000-0000-0000-0003-000000000011");
    public static readonly Guid IdFiliereCreer = Guid.Parse("00000000-0000-0000-0003-000000000012");
    public static readonly Guid IdStatutEnseignantConsulter = Guid.Parse("00000000-0000-0000-0003-000000000013");
    public static readonly Guid IdStatutEnseignantCreer = Guid.Parse("00000000-0000-0000-0003-000000000014");
    public static readonly Guid IdEnseignantConsulter = Guid.Parse("00000000-0000-0000-0003-000000000015");
    public static readonly Guid IdEnseignantCreer = Guid.Parse("00000000-0000-0000-0003-000000000016");
    public static readonly Guid IdMatiereConsulter = Guid.Parse("00000000-0000-0000-0003-000000000017");
    public static readonly Guid IdMatiereCreer = Guid.Parse("00000000-0000-0000-0003-000000000018");
    public static readonly Guid IdNiveauClasseConsulter = Guid.Parse("00000000-0000-0000-0003-000000000019");
    public static readonly Guid IdNiveauClasseCreer = Guid.Parse("00000000-0000-0000-0003-000000000020");
    public static readonly Guid IdClasseConsulter = Guid.Parse("00000000-0000-0000-0003-000000000021");
    public static readonly Guid IdClasseCreer = Guid.Parse("00000000-0000-0000-0003-000000000022");
    public static readonly Guid IdAffectationEnseignantConsulter = Guid.Parse("00000000-0000-0000-0003-000000000023");
    public static readonly Guid IdAffectationEnseignantCreer = Guid.Parse("00000000-0000-0000-0003-000000000024");
    public static readonly Guid IdEtablissementCycleConsulter = Guid.Parse("00000000-0000-0000-0003-000000000025");
    public static readonly Guid IdEtablissementCycleCreer = Guid.Parse("00000000-0000-0000-0003-000000000026");
    public static readonly Guid IdStatutEleveConsulter = Guid.Parse("00000000-0000-0000-0003-000000000027");
    public static readonly Guid IdStatutEleveCreer = Guid.Parse("00000000-0000-0000-0003-000000000028");
    public static readonly Guid IdEleveConsulter = Guid.Parse("00000000-0000-0000-0003-000000000029");
    public static readonly Guid IdEleveCreer = Guid.Parse("00000000-0000-0000-0003-000000000030");
    public static readonly Guid IdInscriptionConsulter = Guid.Parse("00000000-0000-0000-0003-000000000031");
    public static readonly Guid IdInscriptionCreer = Guid.Parse("00000000-0000-0000-0003-000000000032");
    public static readonly Guid IdPeriodeNotationConsulter = Guid.Parse("00000000-0000-0000-0003-000000000033");
    public static readonly Guid IdPeriodeNotationCreer = Guid.Parse("00000000-0000-0000-0003-000000000034");
    public static readonly Guid IdCoefficientMatiereConsulter = Guid.Parse("00000000-0000-0000-0003-000000000035");
    public static readonly Guid IdCoefficientMatiereCreer = Guid.Parse("00000000-0000-0000-0003-000000000036");
    public static readonly Guid IdBaremeNotationConsulter = Guid.Parse("00000000-0000-0000-0003-000000000037");
    public static readonly Guid IdBaremeNotationCreer = Guid.Parse("00000000-0000-0000-0003-000000000038");
    public static readonly Guid IdTypeEvaluationConsulter = Guid.Parse("00000000-0000-0000-0003-000000000039");
    public static readonly Guid IdTypeEvaluationCreer = Guid.Parse("00000000-0000-0000-0003-000000000040");
    public static readonly Guid IdEvaluationConsulter = Guid.Parse("00000000-0000-0000-0003-000000000041");
    public static readonly Guid IdEvaluationCreer = Guid.Parse("00000000-0000-0000-0003-000000000042");
    public static readonly Guid IdEvaluationSoumettre = Guid.Parse("00000000-0000-0000-0003-000000000043");
    public static readonly Guid IdEvaluationValider = Guid.Parse("00000000-0000-0000-0003-000000000044");
    public static readonly Guid IdNoteConsulter = Guid.Parse("00000000-0000-0000-0003-000000000045");
    public static readonly Guid IdNoteCreer = Guid.Parse("00000000-0000-0000-0003-000000000046");
    public static readonly Guid IdNoteModifier = Guid.Parse("00000000-0000-0000-0003-000000000047");
    public static readonly Guid IdTuteurConsulter = Guid.Parse("00000000-0000-0000-0003-000000000048");
    public static readonly Guid IdTuteurCreer = Guid.Parse("00000000-0000-0000-0003-000000000049");
    public static readonly Guid IdEleveTuteurConsulter = Guid.Parse("00000000-0000-0000-0003-000000000050");
    public static readonly Guid IdEleveTuteurCreer = Guid.Parse("00000000-0000-0000-0003-000000000051");
    public static readonly Guid IdTypeDocumentConsulter = Guid.Parse("00000000-0000-0000-0003-000000000052");
    public static readonly Guid IdTypeDocumentCreer = Guid.Parse("00000000-0000-0000-0003-000000000053");
    public static readonly Guid IdDocumentEleveConsulter = Guid.Parse("00000000-0000-0000-0003-000000000054");
    public static readonly Guid IdDocumentEleveCreer = Guid.Parse("00000000-0000-0000-0003-000000000055");
    public static readonly Guid IdHistoriqueScolaireConsulter = Guid.Parse("00000000-0000-0000-0003-000000000056");
    public static readonly Guid IdHistoriqueScolaireCreer = Guid.Parse("00000000-0000-0000-0003-000000000057");
    public static readonly Guid IdEleveChangerStatut = Guid.Parse("00000000-0000-0000-0003-000000000058");
    public static readonly Guid IdHistoriqueStatutEleveConsulter = Guid.Parse("00000000-0000-0000-0003-000000000059");
    public static readonly Guid IdMotifAbsenceConsulter = Guid.Parse("00000000-0000-0000-0003-000000000060");
    public static readonly Guid IdMotifAbsenceCreer = Guid.Parse("00000000-0000-0000-0003-000000000061");
    public static readonly Guid IdPresenceConsulter = Guid.Parse("00000000-0000-0000-0003-000000000062");
    public static readonly Guid IdPresenceCreer = Guid.Parse("00000000-0000-0000-0003-000000000063");
    public static readonly Guid IdPresenceJustifier = Guid.Parse("00000000-0000-0000-0003-000000000064");
    public static readonly Guid IdAutorisationSortieConsulter = Guid.Parse("00000000-0000-0000-0003-000000000065");
    public static readonly Guid IdAutorisationSortieCreer = Guid.Parse("00000000-0000-0000-0003-000000000066");
    public static readonly Guid IdAutorisationSortieChangerStatut = Guid.Parse("00000000-0000-0000-0003-000000000067");
    public static readonly Guid IdAlerteAbsenceConsulter = Guid.Parse("00000000-0000-0000-0003-000000000068");
    public static readonly Guid IdAlerteAbsenceCreer = Guid.Parse("00000000-0000-0000-0003-000000000069");
    public static readonly Guid IdAlerteAbsenceChangerStatut = Guid.Parse("00000000-0000-0000-0003-000000000070");
    public static readonly Guid IdTypeIncidentConsulter = Guid.Parse("00000000-0000-0000-0003-000000000071");
    public static readonly Guid IdTypeIncidentCreer = Guid.Parse("00000000-0000-0000-0003-000000000072");
    public static readonly Guid IdIncidentDisciplinaireConsulter = Guid.Parse("00000000-0000-0000-0003-000000000073");
    public static readonly Guid IdIncidentDisciplinaireCreer = Guid.Parse("00000000-0000-0000-0003-000000000074");
    public static readonly Guid IdIncidentDisciplinaireChangerStatut = Guid.Parse("00000000-0000-0000-0003-000000000075");
    public static readonly Guid IdTypeSanctionConsulter = Guid.Parse("00000000-0000-0000-0003-000000000076");
    public static readonly Guid IdTypeSanctionCreer = Guid.Parse("00000000-0000-0000-0003-000000000077");
    public static readonly Guid IdSanctionConsulter = Guid.Parse("00000000-0000-0000-0003-000000000078");
    public static readonly Guid IdSanctionCreer = Guid.Parse("00000000-0000-0000-0003-000000000079");
    public static readonly Guid IdSanctionChangerStatut = Guid.Parse("00000000-0000-0000-0003-000000000080");
    public static readonly Guid IdSynthesePeriodeGenerer = Guid.Parse("00000000-0000-0000-0003-000000000081");
    public static readonly Guid IdSynthesePeriodeConsulter = Guid.Parse("00000000-0000-0000-0003-000000000082");
    public static readonly Guid IdTypeFraisConsulter = Guid.Parse("00000000-0000-0000-0003-000000000083");
    public static readonly Guid IdTypeFraisCreer = Guid.Parse("00000000-0000-0000-0003-000000000084");
    public static readonly Guid IdPeriodeFraisConsulter = Guid.Parse("00000000-0000-0000-0003-000000000085");
    public static readonly Guid IdPeriodeFraisCreer = Guid.Parse("00000000-0000-0000-0003-000000000086");
    public static readonly Guid IdModePaiementConsulter = Guid.Parse("00000000-0000-0000-0003-000000000087");
    public static readonly Guid IdModePaiementCreer = Guid.Parse("00000000-0000-0000-0003-000000000088");
    public static readonly Guid IdEcheancierConsulter = Guid.Parse("00000000-0000-0000-0003-000000000089");
    public static readonly Guid IdEcheancierCreer = Guid.Parse("00000000-0000-0000-0003-000000000090");
    public static readonly Guid IdPaiementConsulter = Guid.Parse("00000000-0000-0000-0003-000000000091");
    public static readonly Guid IdPaiementCreer = Guid.Parse("00000000-0000-0000-0003-000000000092");
    public static readonly Guid IdRecuConsulter = Guid.Parse("00000000-0000-0000-0003-000000000093");
    public static readonly Guid IdRecuAnnuler = Guid.Parse("00000000-0000-0000-0003-000000000094");
    public static readonly Guid IdSyntheseFinanciereConsulter = Guid.Parse("00000000-0000-0000-0003-000000000095");
    public static readonly Guid IdGabaritBulletinConsulter = Guid.Parse("00000000-0000-0000-0003-000000000096");
    public static readonly Guid IdGabaritBulletinCreer = Guid.Parse("00000000-0000-0000-0003-000000000097");
    public static readonly Guid IdBulletinGenerer = Guid.Parse("00000000-0000-0000-0003-000000000098");
    public static readonly Guid IdBulletinPublier = Guid.Parse("00000000-0000-0000-0003-000000000099");
    public static readonly Guid IdBulletinConsulter = Guid.Parse("00000000-0000-0000-0003-000000000100");
    public static readonly Guid IdAppareilConsulter = Guid.Parse("00000000-0000-0000-0003-000000000101");
    public static readonly Guid IdAppareilCreer = Guid.Parse("00000000-0000-0000-0003-000000000102");
    public static readonly Guid IdJournalSynchronisationConsulter = Guid.Parse("00000000-0000-0000-0003-000000000103");
    public static readonly Guid IdJournalSynchronisationCommencer = Guid.Parse("00000000-0000-0000-0003-000000000104");
    public static readonly Guid IdJournalSynchronisationTerminer = Guid.Parse("00000000-0000-0000-0003-000000000105");
    public static readonly Guid IdJournalConflitConsulter = Guid.Parse("00000000-0000-0000-0003-000000000106");
    public static readonly Guid IdJournalConflitCreer = Guid.Parse("00000000-0000-0000-0003-000000000107");
    public static readonly Guid IdJournalConflitChangerStatut = Guid.Parse("00000000-0000-0000-0003-000000000108");
    public static readonly Guid IdCreneauEdtConsulter = Guid.Parse("00000000-0000-0000-0003-000000000109");
    public static readonly Guid IdCreneauEdtCreer = Guid.Parse("00000000-0000-0000-0003-000000000110");
    public static readonly Guid IdCreneauEdtModifier = Guid.Parse("00000000-0000-0000-0003-000000000111");
    public static readonly Guid IdCreneauEdtArchiver = Guid.Parse("00000000-0000-0000-0003-000000000164");
    public static readonly Guid IdDocumentGenereConsulter = Guid.Parse("00000000-0000-0000-0003-000000000112");
    public static readonly Guid IdDocumentGenereCreer = Guid.Parse("00000000-0000-0000-0003-000000000113");
    public static readonly Guid IdSynchronisationPousser = Guid.Parse("00000000-0000-0000-0003-000000000114");
    public static readonly Guid IdSynchronisationTirer = Guid.Parse("00000000-0000-0000-0003-000000000115");
    public static readonly Guid IdClasseModifier = Guid.Parse("00000000-0000-0000-0003-000000000116");
    public static readonly Guid IdClasseArchiver = Guid.Parse("00000000-0000-0000-0003-000000000165");
    public static readonly Guid IdEnseignantModifier = Guid.Parse("00000000-0000-0000-0003-000000000117");
    public static readonly Guid IdEnseignantDesactiver = Guid.Parse("00000000-0000-0000-0003-000000000118");
    public static readonly Guid IdDocumentEnseignantConsulter = Guid.Parse("00000000-0000-0000-0003-000000000119");
    public static readonly Guid IdDocumentEnseignantCreer = Guid.Parse("00000000-0000-0000-0003-000000000120");
    public static readonly Guid IdMatiereModifier = Guid.Parse("00000000-0000-0000-0003-000000000121");
    public static readonly Guid IdMatiereArchiver = Guid.Parse("00000000-0000-0000-0003-000000000122");
    public static readonly Guid IdEvaluationModifier = Guid.Parse("00000000-0000-0000-0003-000000000123");
    public static readonly Guid IdPresenceModifier = Guid.Parse("00000000-0000-0000-0003-000000000124");
    public static readonly Guid IdSessionExamenConsulter = Guid.Parse("00000000-0000-0000-0003-000000000125");
    public static readonly Guid IdSessionExamenCreer = Guid.Parse("00000000-0000-0000-0003-000000000126");
    public static readonly Guid IdSessionExamenTransmettre = Guid.Parse("00000000-0000-0000-0003-000000000127");
    public static readonly Guid IdSessionExamenConvoquer = Guid.Parse("00000000-0000-0000-0003-000000000128");
    public static readonly Guid IdCandidatExamenEnregistrerResultat = Guid.Parse("00000000-0000-0000-0003-000000000129");
    public static readonly Guid IdEtablissementTypeEnseignementConsulter = Guid.Parse("00000000-0000-0000-0003-000000000130");
    public static readonly Guid IdEtablissementTypeEnseignementCreer = Guid.Parse("00000000-0000-0000-0003-000000000131");
    public static readonly Guid IdGrilleTarifaireConsulter = Guid.Parse("00000000-0000-0000-0003-000000000132");
    public static readonly Guid IdGrilleTarifaireCreer = Guid.Parse("00000000-0000-0000-0003-000000000133");
    public static readonly Guid IdJournalAuditConsulter = Guid.Parse("00000000-0000-0000-0003-000000000134");
    public static readonly Guid IdEleveModifier = Guid.Parse("00000000-0000-0000-0003-000000000135");
    public static readonly Guid IdAnneeScolaireModifier = Guid.Parse("00000000-0000-0000-0003-000000000136");
    public static readonly Guid IdAnneeScolaireArchiver = Guid.Parse("00000000-0000-0000-0003-000000000137");
    public static readonly Guid IdPeriodeNotationModifier = Guid.Parse("00000000-0000-0000-0003-000000000138");
    public static readonly Guid IdPeriodeNotationArchiver = Guid.Parse("00000000-0000-0000-0003-000000000139");
    public static readonly Guid IdNiveauClasseModifier = Guid.Parse("00000000-0000-0000-0003-000000000140");
    public static readonly Guid IdNiveauClasseArchiver = Guid.Parse("00000000-0000-0000-0003-000000000141");
    public static readonly Guid IdTypeEvaluationModifier = Guid.Parse("00000000-0000-0000-0003-000000000142");
    public static readonly Guid IdTypeEvaluationArchiver = Guid.Parse("00000000-0000-0000-0003-000000000143");
    public static readonly Guid IdFiliereModifier = Guid.Parse("00000000-0000-0000-0003-000000000144");
    public static readonly Guid IdFiliereArchiver = Guid.Parse("00000000-0000-0000-0003-000000000145");
    public static readonly Guid IdGrilleTarifaireModifier = Guid.Parse("00000000-0000-0000-0003-000000000146");
    public static readonly Guid IdGrilleTarifaireArchiver = Guid.Parse("00000000-0000-0000-0003-000000000147");
    public static readonly Guid IdStageConsulter = Guid.Parse("00000000-0000-0000-0003-000000000148");
    public static readonly Guid IdStageCreer = Guid.Parse("00000000-0000-0000-0003-000000000149");
    public static readonly Guid IdStageModifier = Guid.Parse("00000000-0000-0000-0003-000000000150");
    public static readonly Guid IdStageArchiver = Guid.Parse("00000000-0000-0000-0003-000000000151");
    public static readonly Guid IdTypeFraisArchiver = Guid.Parse("00000000-0000-0000-0003-000000000152");
    public static readonly Guid IdPeriodeFraisArchiver = Guid.Parse("00000000-0000-0000-0003-000000000153");
    public static readonly Guid IdModePaiementArchiver = Guid.Parse("00000000-0000-0000-0003-000000000154");
    public static readonly Guid IdCategorieDepenseConsulter = Guid.Parse("00000000-0000-0000-0003-000000000155");
    public static readonly Guid IdCategorieDepenseCreer = Guid.Parse("00000000-0000-0000-0003-000000000156");
    public static readonly Guid IdCategorieDepenseArchiver = Guid.Parse("00000000-0000-0000-0003-000000000157");
    public static readonly Guid IdDepenseConsulter = Guid.Parse("00000000-0000-0000-0003-000000000158");
    public static readonly Guid IdDepenseCreer = Guid.Parse("00000000-0000-0000-0003-000000000159");
    public static readonly Guid IdDepenseAnnuler = Guid.Parse("00000000-0000-0000-0003-000000000160");
    public static readonly Guid IdDocumentGenereSupprimer = Guid.Parse("00000000-0000-0000-0003-000000000161");
    public static readonly Guid IdRoleConsulter = Guid.Parse("00000000-0000-0000-0003-000000000162");

    // Carte scolaire (RAPPORT.md §127.6-E, lot 2) : établir, exporter et imprimer ; remplacer ou déclarer perdue.
    public static readonly Guid IdCarteScolaireEmettre = Guid.Parse("00000000-0000-0000-0003-000000000166");
    public static readonly Guid IdCarteScolaireRemplacer = Guid.Parse("00000000-0000-0000-0003-000000000167");

    // Signature et cachet de l'établissement (RAPPORT.md §127.5, lot 4) : déposer, remplacer, retirer — rôle de direction seulement.
    public static readonly Guid IdEtablissementSignatureGerer = Guid.Parse("00000000-0000-0000-0003-000000000168");

    // Justifier une absence après le délai des règles académiques (RAPPORT.md §138) : direction seulement.
    public static readonly Guid IdPresenceJustifierHorsDelai = Guid.Parse("00000000-0000-0000-0003-000000000169");
    public static readonly Guid IdEcheancierModifier = Guid.Parse("00000000-0000-0000-0003-000000000163");
    // Finances, Travail 1b : réduire, annuler/exonérer et rembourser un frais d'élève — direction et comptabilité.
    public static readonly Guid IdFraisReduire = Guid.Parse("00000000-0000-0000-0003-000000000170");
    public static readonly Guid IdFraisAnnuler = Guid.Parse("00000000-0000-0000-0003-000000000171");
    public static readonly Guid IdFraisRembourser = Guid.Parse("00000000-0000-0000-0003-000000000172");
    public static readonly Guid IdFraisParametrer = Guid.Parse("00000000-0000-0000-0003-000000000173");

    // Changement de classe en cours d'année (RAPPORT.md §223).
    public static readonly Guid IdInscriptionChangerClasse = Guid.Parse("00000000-0000-0000-0003-000000000174");
    private static readonly DateTime DateSeed = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("permission");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("permission_id");
        builder.Property(p => p.Module).HasColumnName("module").IsRequired().HasMaxLength(50);
        builder.Property(p => p.Action).HasColumnName("action").IsRequired().HasMaxLength(50);
        builder.Property(p => p.Portee).HasColumnName("portee").HasMaxLength(50);
        builder.Property(p => p.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(p => p.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();
        builder.Ignore(p => p.Code);
        builder.HasIndex(p => new { p.Module, p.Action }).IsUnique();

        builder.HasData(
            Seed(IdUtilisateurConsulter, "utilisateur", "consulter"),
            Seed(IdUtilisateurCreer, "utilisateur", "creer"),
            Seed(IdUtilisateurModifier, "utilisateur", "modifier"),
            Seed(IdUtilisateurDesactiver, "utilisateur", "desactiver"),
            Seed(IdEtablissementConsulter, "etablissement", "consulter"),
            Seed(IdEtablissementModifier, "etablissement", "modifier"),
            Seed(IdAnneeScolaireConsulter, "annee_scolaire", "consulter"),
            Seed(IdAnneeScolaireCreer, "annee_scolaire", "creer"),
            Seed(IdTypeFiliereConsulter, "type_filiere", "consulter"),
            Seed(IdTypeFiliereCreer, "type_filiere", "creer"),
            Seed(IdFiliereConsulter, "filiere", "consulter"),
            Seed(IdFiliereCreer, "filiere", "creer"),
            Seed(IdStatutEnseignantConsulter, "statut_enseignant", "consulter"),
            Seed(IdStatutEnseignantCreer, "statut_enseignant", "creer"),
            Seed(IdEnseignantConsulter, "enseignant", "consulter"),
            Seed(IdEnseignantCreer, "enseignant", "creer"),
            Seed(IdMatiereConsulter, "matiere", "consulter"),
            Seed(IdMatiereCreer, "matiere", "creer"),
            Seed(IdNiveauClasseConsulter, "niveau_classe", "consulter"),
            Seed(IdNiveauClasseCreer, "niveau_classe", "creer"),
            Seed(IdClasseConsulter, "classe", "consulter"),
            Seed(IdClasseCreer, "classe", "creer"),
            Seed(IdAffectationEnseignantConsulter, "affectation_enseignant", "consulter"),
            Seed(IdAffectationEnseignantCreer, "affectation_enseignant", "creer"),
            Seed(IdEtablissementCycleConsulter, "etablissement_cycle", "consulter"),
            Seed(IdEtablissementCycleCreer, "etablissement_cycle", "creer"),
            Seed(IdStatutEleveConsulter, "statut_eleve", "consulter"),
            Seed(IdStatutEleveCreer, "statut_eleve", "creer"),
            Seed(IdEleveConsulter, "eleve", "consulter"),
            Seed(IdEleveCreer, "eleve", "creer"),
            Seed(IdInscriptionConsulter, "inscription", "consulter"),
            Seed(IdInscriptionCreer, "inscription", "creer"),
            Seed(IdPeriodeNotationConsulter, "periode_notation", "consulter"),
            Seed(IdPeriodeNotationCreer, "periode_notation", "creer"),
            Seed(IdCoefficientMatiereConsulter, "coefficient_matiere", "consulter"),
            Seed(IdCoefficientMatiereCreer, "coefficient_matiere", "creer"),
            Seed(IdBaremeNotationConsulter, "bareme_notation", "consulter"),
            Seed(IdBaremeNotationCreer, "bareme_notation", "creer"),
            Seed(IdTypeEvaluationConsulter, "type_evaluation", "consulter"),
            Seed(IdTypeEvaluationCreer, "type_evaluation", "creer"),
            Seed(IdEvaluationConsulter, "evaluation", "consulter"),
            Seed(IdEvaluationCreer, "evaluation", "creer"),
            Seed(IdEvaluationSoumettre, "evaluation", "soumettre"),
            Seed(IdEvaluationValider, "evaluation", "valider"),
            Seed(IdNoteConsulter, "note", "consulter"),
            Seed(IdNoteCreer, "note", "creer"),
            Seed(IdNoteModifier, "note", "modifier"),
            Seed(IdTuteurConsulter, "tuteur", "consulter"),
            Seed(IdTuteurCreer, "tuteur", "creer"),
            Seed(IdEleveTuteurConsulter, "eleve_tuteur", "consulter"),
            Seed(IdEleveTuteurCreer, "eleve_tuteur", "creer"),
            Seed(IdTypeDocumentConsulter, "type_document", "consulter"),
            Seed(IdTypeDocumentCreer, "type_document", "creer"),
            Seed(IdDocumentEleveConsulter, "document_eleve", "consulter"),
            Seed(IdDocumentEleveCreer, "document_eleve", "creer"),
            Seed(IdHistoriqueScolaireConsulter, "historique_scolaire", "consulter"),
            Seed(IdHistoriqueScolaireCreer, "historique_scolaire", "creer"),
            Seed(IdEleveChangerStatut, "eleve", "changer_statut"),
            Seed(IdHistoriqueStatutEleveConsulter, "historique_statut_eleve", "consulter"),
            Seed(IdMotifAbsenceConsulter, "motif_absence", "consulter"),
            Seed(IdMotifAbsenceCreer, "motif_absence", "creer"),
            Seed(IdPresenceConsulter, "presence", "consulter"),
            Seed(IdPresenceCreer, "presence", "creer"),
            Seed(IdPresenceJustifier, "presence", "justifier"),
            Seed(IdAutorisationSortieConsulter, "autorisation_sortie", "consulter"),
            Seed(IdAutorisationSortieCreer, "autorisation_sortie", "creer"),
            Seed(IdAutorisationSortieChangerStatut, "autorisation_sortie", "changer_statut"),
            Seed(IdAlerteAbsenceConsulter, "alerte_absence", "consulter"),
            Seed(IdAlerteAbsenceCreer, "alerte_absence", "creer"),
            Seed(IdAlerteAbsenceChangerStatut, "alerte_absence", "changer_statut"),
            Seed(IdTypeIncidentConsulter, "type_incident", "consulter"),
            Seed(IdTypeIncidentCreer, "type_incident", "creer"),
            Seed(IdIncidentDisciplinaireConsulter, "incident_disciplinaire", "consulter"),
            Seed(IdIncidentDisciplinaireCreer, "incident_disciplinaire", "creer"),
            Seed(IdIncidentDisciplinaireChangerStatut, "incident_disciplinaire", "changer_statut"),
            Seed(IdTypeSanctionConsulter, "type_sanction", "consulter"),
            Seed(IdTypeSanctionCreer, "type_sanction", "creer"),
            Seed(IdSanctionConsulter, "sanction", "consulter"),
            Seed(IdSanctionCreer, "sanction", "creer"),
            Seed(IdSanctionChangerStatut, "sanction", "changer_statut"),
            Seed(IdSynthesePeriodeGenerer, "synthese_periode", "generer"),
            Seed(IdSynthesePeriodeConsulter, "synthese_periode", "consulter"),
            Seed(IdTypeFraisConsulter, "type_frais", "consulter"),
            Seed(IdTypeFraisCreer, "type_frais", "creer"),
            Seed(IdPeriodeFraisConsulter, "periode_frais", "consulter"),
            Seed(IdPeriodeFraisCreer, "periode_frais", "creer"),
            Seed(IdModePaiementConsulter, "mode_paiement", "consulter"),
            Seed(IdModePaiementCreer, "mode_paiement", "creer"),
            Seed(IdEcheancierConsulter, "echeancier", "consulter"),
            Seed(IdEcheancierCreer, "echeancier", "creer"),
            Seed(IdEcheancierModifier, "echeancier", "modifier"),
            Seed(IdPaiementConsulter, "paiement", "consulter"),
            Seed(IdPaiementCreer, "paiement", "creer"),
            Seed(IdRecuConsulter, "recu", "consulter"),
            Seed(IdRecuAnnuler, "recu", "annuler"),
            Seed(IdSyntheseFinanciereConsulter, "synthese_financiere", "consulter"),
            Seed(IdGabaritBulletinConsulter, "gabarit_bulletin", "consulter"),
            Seed(IdGabaritBulletinCreer, "gabarit_bulletin", "creer"),
            Seed(IdBulletinGenerer, "bulletin", "generer"),
            Seed(IdBulletinPublier, "bulletin", "publier"),
            Seed(IdBulletinConsulter, "bulletin", "consulter"),
            Seed(IdAppareilConsulter, "appareil", "consulter"),
            Seed(IdAppareilCreer, "appareil", "creer"),
            Seed(IdJournalSynchronisationConsulter, "journal_synchronisation", "consulter"),
            Seed(IdJournalSynchronisationCommencer, "journal_synchronisation", "commencer"),
            Seed(IdJournalSynchronisationTerminer, "journal_synchronisation", "terminer"),
            Seed(IdJournalConflitConsulter, "journal_conflit", "consulter"),
            Seed(IdJournalConflitCreer, "journal_conflit", "creer"),
            Seed(IdJournalConflitChangerStatut, "journal_conflit", "changer_statut"),
            Seed(IdCreneauEdtConsulter, "creneau_edt", "consulter"),
            Seed(IdCreneauEdtCreer, "creneau_edt", "creer"),
            Seed(IdCreneauEdtModifier, "creneau_edt", "modifier"),
            Seed(IdCreneauEdtArchiver, "creneau_edt", "archiver"),
            Seed(IdDocumentGenereConsulter, "document_genere", "consulter"),
            Seed(IdDocumentGenereCreer, "document_genere", "creer"),
            Seed(IdSynchronisationPousser, "synchronisation", "pousser"),
            Seed(IdSynchronisationTirer, "synchronisation", "tirer"),
            Seed(IdClasseModifier, "classe", "modifier"),
            Seed(IdClasseArchiver, "classe", "archiver"),
            Seed(IdEnseignantModifier, "enseignant", "modifier"),
            Seed(IdEnseignantDesactiver, "enseignant", "desactiver"),
            Seed(IdDocumentEnseignantConsulter, "document_enseignant", "consulter"),
            Seed(IdDocumentEnseignantCreer, "document_enseignant", "creer"),
            Seed(IdMatiereModifier, "matiere", "modifier"),
            Seed(IdMatiereArchiver, "matiere", "archiver"),
            Seed(IdEvaluationModifier, "evaluation", "modifier"),
            Seed(IdPresenceModifier, "presence", "modifier"),
            Seed(IdSessionExamenConsulter, "session_examen", "consulter"),
            Seed(IdSessionExamenCreer, "session_examen", "creer"),
            Seed(IdSessionExamenTransmettre, "session_examen", "transmettre"),
            Seed(IdSessionExamenConvoquer, "session_examen", "convoquer"),
            Seed(IdCandidatExamenEnregistrerResultat, "candidat_examen", "enregistrer_resultat"),
            Seed(IdEtablissementTypeEnseignementConsulter, "etablissement_type_enseignement", "consulter"),
            Seed(IdEtablissementTypeEnseignementCreer, "etablissement_type_enseignement", "creer"),
            Seed(IdGrilleTarifaireConsulter, "grille_tarifaire", "consulter"),
            Seed(IdGrilleTarifaireCreer, "grille_tarifaire", "creer"),
            Seed(IdJournalAuditConsulter, "journal_audit", "consulter"),
            Seed(IdEleveModifier, "eleve", "modifier"),
            Seed(IdAnneeScolaireModifier, "annee_scolaire", "modifier"),
            Seed(IdAnneeScolaireArchiver, "annee_scolaire", "archiver"),
            Seed(IdPeriodeNotationModifier, "periode_notation", "modifier"),
            Seed(IdPeriodeNotationArchiver, "periode_notation", "archiver"),
            Seed(IdNiveauClasseModifier, "niveau_classe", "modifier"),
            Seed(IdNiveauClasseArchiver, "niveau_classe", "archiver"),
            Seed(IdTypeEvaluationModifier, "type_evaluation", "modifier"),
            Seed(IdTypeEvaluationArchiver, "type_evaluation", "archiver"),
            Seed(IdFiliereModifier, "filiere", "modifier"),
            Seed(IdFiliereArchiver, "filiere", "archiver"),
            Seed(IdGrilleTarifaireModifier, "grille_tarifaire", "modifier"),
            Seed(IdGrilleTarifaireArchiver, "grille_tarifaire", "archiver"),
            Seed(IdStageConsulter, "stage", "consulter"),
            Seed(IdStageCreer, "stage", "creer"),
            Seed(IdStageModifier, "stage", "modifier"),
            Seed(IdStageArchiver, "stage", "archiver"),
            Seed(IdTypeFraisArchiver, "type_frais", "archiver"),
            Seed(IdPeriodeFraisArchiver, "periode_frais", "archiver"),
            Seed(IdModePaiementArchiver, "mode_paiement", "archiver"),
            Seed(IdCategorieDepenseConsulter, "categorie_depense", "consulter"),
            Seed(IdCategorieDepenseCreer, "categorie_depense", "creer"),
            Seed(IdCategorieDepenseArchiver, "categorie_depense", "archiver"),
            Seed(IdDepenseConsulter, "depense", "consulter"),
            Seed(IdDepenseCreer, "depense", "creer"),
            Seed(IdDepenseAnnuler, "depense", "annuler"),
            Seed(IdDocumentGenereSupprimer, "document_genere", "supprimer"),
            Seed(IdRoleConsulter, "role", "consulter"),
            Seed(IdCarteScolaireEmettre, "carte_scolaire", "emettre"),
            Seed(IdCarteScolaireRemplacer, "carte_scolaire", "remplacer"),
            Seed(IdEtablissementSignatureGerer, "etablissement", "signature_gerer"),
            Seed(IdPresenceJustifierHorsDelai, "presence", "justifier_hors_delai"),
            Seed(IdFraisReduire, "frais", "reduire"),
            Seed(IdFraisAnnuler, "frais", "annuler"),
            Seed(IdFraisRembourser, "frais", "rembourser"),
            Seed(IdFraisParametrer, "frais", "parametrer"),
            Seed(IdInscriptionChangerClasse, "inscription", "changer_classe"));
    }

    private static object Seed(Guid id, string module, string action) => new
    {
        Id = id,
        Module = module,
        Action = action,
        Portee = (string?)null,
        DateCreation = DateSeed,
        DateModification = (DateTime?)null,
        EstSupprime = false,
        SupprimeLe = (DateTime?)null,
        SupprimeParId = (Guid?)null,
        HorodatagesChamps = "{}"
    };
}
