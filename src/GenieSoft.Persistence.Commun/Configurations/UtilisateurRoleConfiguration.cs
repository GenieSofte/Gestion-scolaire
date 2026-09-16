using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class UtilisateurRoleConfiguration : IEntityTypeConfiguration<UtilisateurRole>
{
    public void Configure(EntityTypeBuilder<UtilisateurRole> builder)
    {
        builder.ToTable("utilisateur_role");
        builder.HasKey(ur => ur.Id);
        builder.Property(ur => ur.Id).HasColumnName("utilisateur_role_id");
        builder.Property(ur => ur.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(ur => ur.UtilisateurId).HasColumnName("utilisateur_id").IsRequired();
        builder.Property(ur => ur.RoleId).HasColumnName("role_id").IsRequired();
        builder.Property(ur => ur.RolePrincipal).HasColumnName("role_principal").IsRequired();
        builder.Property(ur => ur.AttribuePar).HasColumnName("attribue_par");
        builder.Property(ur => ur.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(ur => ur.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(ur => new { ur.EtablissementId, ur.UtilisateurId });
        builder.HasIndex(ur => new { ur.UtilisateurId, ur.RoleId }).IsUnique();
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(ur => ur.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(ur => ur.UtilisateurId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Role>().WithMany().HasForeignKey(ur => ur.RoleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(ur => ur.AttribuePar).OnDelete(DeleteBehavior.SetNull);
    }
}
