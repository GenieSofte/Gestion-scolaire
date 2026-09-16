using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public static readonly Guid IdRoleAdministrateur = Guid.Parse("00000000-0000-0000-0002-000000000001");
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

        builder.HasData(new
        {
            Id = IdRoleAdministrateur,
            Code = "ADMINISTRATEUR",
            Nom = "Administrateur",
            Description = (string?)"Accès complet à l'établissement",
            Systeme = true,
            EtablissementId = (Guid?)null,
            DateCreation = DateSeed,
            DateModification = (DateTime?)null,
            EstSupprime = false,
            SupprimeLe = (DateTime?)null,
            SupprimeParId = (Guid?)null,
            HorodatagesChamps = "{}"
        });
    }
}
