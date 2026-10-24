using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

/// <summary>Propre au serveur (Infrastructure, pas Persistence.Commun) : la base des postes ne contient jamais de code de secours.</summary>
public sealed class CodeSecoursConfiguration : IEntityTypeConfiguration<CodeSecours>
{
    public void Configure(EntityTypeBuilder<CodeSecours> builder)
    {
        builder.ToTable("code_secours");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("code_secours_id");
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(c => c.UtilisateurId).HasColumnName("utilisateur_id").IsRequired();
        builder.Property(c => c.Empreinte).HasColumnName("empreinte").IsRequired().HasMaxLength(64);
        builder.Property(c => c.GenereLe).HasColumnName("genere_le").IsRequired();
        builder.Property(c => c.UtiliseLe).HasColumnName("utilise_le");
        builder.Ignore(c => c.EstUtilise);

        builder.HasIndex(c => new { c.EtablissementId, c.UtilisateurId });
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(c => c.UtilisateurId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
