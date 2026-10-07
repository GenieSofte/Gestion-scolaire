using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public static readonly Guid IdRoleAdministrateur = Guid.Parse("00000000-0000-0000-0002-000000000001");

    /// <summary>4 rôles système ajoutés (audit RBAC, 2026-10-07) : jusqu'ici seul Administrateur
    /// existait, laissant tout nouvel utilisateur sans aucun rôle (donc sans aucune permission).
    /// Bundles pensés par métier scolaire réel plutôt qu'un constructeur de permissions à la carte —
    /// voir RolePermissionConfiguration pour le détail de chaque bundle.</summary>
    public static readonly Guid IdRoleEnseignant = Guid.Parse("00000000-0000-0000-0002-000000000002");
    public static readonly Guid IdRoleSecretariat = Guid.Parse("00000000-0000-0000-0002-000000000003");
    public static readonly Guid IdRoleComptable = Guid.Parse("00000000-0000-0000-0002-000000000004");
    public static readonly Guid IdRoleVieScolaire = Guid.Parse("00000000-0000-0000-0002-000000000005");
    private static readonly DateTime DateSeed = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("role");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("role_id");
        builder.Property(r => r.Code).HasColumnName("code").IsRequired().HasMaxLength(50);
        builder.Property(r => r.Nom).HasColumnName("nom").IsRequired().HasMaxLength(100);
        builder.Property(r => r.Description).HasColumnName("description");
        builder.Property(r => r.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(r => r.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(r => r.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(r => r.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(r => r.EtablissementId).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(
            Seed(IdRoleAdministrateur, "ADMINISTRATEUR", "Administrateur", "Accès complet à l'établissement"),
            Seed(IdRoleEnseignant, "ENSEIGNANT", "Enseignant", "Notes, évaluations, présences et bulletins de ses classes"),
            Seed(IdRoleSecretariat, "SECRETARIAT", "Secrétariat / Scolarité", "Dossiers élèves, inscriptions, documents administratifs"),
            Seed(IdRoleComptable, "COMPTABLE", "Comptable / Finances", "Frais, paiements, reçus et dépenses de l'établissement"),
            Seed(IdRoleVieScolaire, "VIE_SCOLAIRE", "Vie scolaire / Surveillance", "Présences, absences, autorisations de sortie et discipline"));
    }

    private static object Seed(Guid id, string code, string nom, string description) => new
    {
        Id = id,
        Code = code,
        Nom = nom,
        Description = (string?)description,
        Systeme = true,
        EtablissementId = (Guid?)null,
        DateCreation = DateSeed,
        DateModification = (DateTime?)null,
        EstSupprime = false,
        SupprimeLe = (DateTime?)null,
        SupprimeParId = (Guid?)null,
        HorodatagesChamps = "{}"
    };
}
