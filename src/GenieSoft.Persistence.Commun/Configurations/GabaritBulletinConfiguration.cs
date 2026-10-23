using GenieSoft.Domain.Bulletins;
using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class GabaritBulletinConfiguration : IEntityTypeConfiguration<GabaritBulletin>
{
    public static readonly Guid IdGabaritSystemeParDefaut = Guid.Parse("00000000-0000-0000-0005-000000000001");

    /// <summary>"Général (avec rang)" — Point 2 de l'audit (§6.A), calqué sur l'exemple "collège
    /// général" : moyenne de classe et rang affichés pour chaque matière, rang global affiché.</summary>
    public static readonly Guid IdGabaritSystemeGeneralAvecRang = Guid.Parse("00000000-0000-0000-0005-000000000002");

    /// <summary>"Professionnel (sans rang)" — Point 2 de l'audit (§6.A), calqué sur l'exemple
    /// "formation professionnelle" : pas de moyenne de classe ni de rang par matière, pas de rang
    /// global (cet établissement juge un élève sur ses propres notes, pas par comparaison).</summary>
    public static readonly Guid IdGabaritSystemeProfessionnelSansRang = Guid.Parse("00000000-0000-0000-0005-000000000003");

    /// <summary>JSON commun aux 2 gabarits ci-dessous — schéma interprété par
    /// GenieSoft.Client.ViewModels.Documents.SchemaMisePageBulletin (Client, non référencé ici :
    /// ce projet ne connaît que la colonne brute, jamais son contenu).</summary>
    private const string ConfigurationAvecRang =
        """{"AfficherMoyenneClasseParMatiere":true,"AfficherRangParMatiere":true,"AfficherRangGlobal":true}""";

    private const string ConfigurationSansRang =
        """{"AfficherMoyenneClasseParMatiere":false,"AfficherRangParMatiere":false,"AfficherRangGlobal":false}""";

    /// <summary>Définitions typées des modèles fournis (lot 2 du §114) : les anciens gabarits système deviennent la version 1
    /// des deux modèles prêts à l'emploi ; « Gabarit standard », modèle par défaut, prend celle du collège / lycée.</summary>
    private static readonly string DefinitionCollegeLycee = ModelesBulletinPrets.CollegeLycee.Serialiser();

    private static readonly string DefinitionFormationProfessionnelle = ModelesBulletinPrets.FormationProfessionnelle.Serialiser();

    public void Configure(EntityTypeBuilder<GabaritBulletin> builder)
    {
        builder.ToTable("gabarit_bulletin");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).HasColumnName("gabarit_id");
        builder.Property(g => g.Nom).HasColumnName("nom").IsRequired().HasMaxLength(150);
        builder.Property(g => g.EnteteHtml).HasColumnName("entete_html");
        builder.Property(g => g.PiedPageHtml).HasColumnName("pied_page_html");
        builder.Property(g => g.ConfigurationMisePage).HasColumnName("configuration_mise_page").HasColumnType("jsonb");
        builder.Property(g => g.ParDefaut).HasColumnName("par_defaut").IsRequired();
        builder.Property(g => g.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(g => g.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(g => g.ValidationAvantPublication).HasColumnName("validation_avant_publication").IsRequired();
        builder.Property(g => g.Definition).HasColumnName("definition").HasColumnType("jsonb");
        builder.Property(g => g.Version).HasColumnName("version").IsRequired().HasDefaultValue(1);
        builder.Property(g => g.FamilleId).HasColumnName("famille_id");
        builder.Property(g => g.Archive).HasColumnName("archive").IsRequired().HasDefaultValue(false);
        builder.Ignore(g => g.Famille);
        builder.Ignore(g => g.DefinitionTypee);
        builder.Property(g => g.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(g => g.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(g => g.EtablissementId).IsUnique().HasFilter("par_defaut = true AND etablissement_id IS NOT NULL");

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(g => g.EtablissementId).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(new
        {
            Id = IdGabaritSystemeParDefaut,
            Nom = "Gabarit standard",
            EnteteHtml = (string?)null,
            PiedPageHtml = (string?)null,
            ConfigurationMisePage = (string?)null,
            ParDefaut = true,
            Systeme = true,
            EtablissementId = (Guid?)null,
            ValidationAvantPublication = false,
            DateCreation = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            DateModification = (DateTime?)null,
            EstSupprime = false,
            SupprimeLe = (DateTime?)null,
            SupprimeParId = (Guid?)null,
            HorodatagesChamps = "{}",
            Definition = (string?)DefinitionCollegeLycee,
            Version = 1,
            FamilleId = (Guid?)IdGabaritSystemeParDefaut,
            Archive = false
        });

        builder.HasData(new
        {
            Id = IdGabaritSystemeGeneralAvecRang,
            Nom = ModelesBulletinPrets.NomCollegeLycee,
            EnteteHtml = (string?)null,
            PiedPageHtml = (string?)null,
            ConfigurationMisePage = (string?)ConfigurationAvecRang,
            ParDefaut = false,
            Systeme = true,
            EtablissementId = (Guid?)null,
            ValidationAvantPublication = false,
            DateCreation = new DateTime(2026, 10, 19, 0, 0, 0, DateTimeKind.Utc),
            DateModification = (DateTime?)null,
            EstSupprime = false,
            SupprimeLe = (DateTime?)null,
            SupprimeParId = (Guid?)null,
            HorodatagesChamps = "{}",
            Definition = (string?)DefinitionCollegeLycee,
            Version = 1,
            FamilleId = (Guid?)IdGabaritSystemeGeneralAvecRang,
            Archive = false
        });

        builder.HasData(new
        {
            Id = IdGabaritSystemeProfessionnelSansRang,
            Nom = ModelesBulletinPrets.NomFormationProfessionnelle,
            EnteteHtml = (string?)null,
            PiedPageHtml = (string?)null,
            ConfigurationMisePage = (string?)ConfigurationSansRang,
            ParDefaut = false,
            Systeme = true,
            EtablissementId = (Guid?)null,
            ValidationAvantPublication = false,
            DateCreation = new DateTime(2026, 10, 19, 0, 0, 0, DateTimeKind.Utc),
            DateModification = (DateTime?)null,
            EstSupprime = false,
            SupprimeLe = (DateTime?)null,
            SupprimeParId = (Guid?)null,
            HorodatagesChamps = "{}",
            Definition = (string?)DefinitionFormationProfessionnelle,
            Version = 1,
            FamilleId = (Guid?)IdGabaritSystemeProfessionnelSansRang,
            Archive = false
        });
    }
}
