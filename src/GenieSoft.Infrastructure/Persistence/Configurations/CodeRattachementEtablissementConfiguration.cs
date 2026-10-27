using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

/// <summary>Propre au serveur (Infrastructure, pas Persistence.Commun) : la base des postes ne contient jamais de code de rattachement.</summary>
public sealed class CodeRattachementEtablissementConfiguration : IEntityTypeConfiguration<CodeRattachementEtablissement>
{
    public void Configure(EntityTypeBuilder<CodeRattachementEtablissement> builder)
    {
        builder.ToTable("code_rattachement_etablissement");
        builder.HasKey(c => c.EtablissementId);
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(c => c.Code).HasColumnName("code").IsRequired().HasMaxLength(ReglesCodeRattachement.Longueur);
        builder.Property(c => c.CreeLe).HasColumnName("cree_le").IsRequired();

        builder.HasIndex(c => c.Code).IsUnique();
        builder.HasOne<Etablissement>().WithOne().HasForeignKey<CodeRattachementEtablissement>(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
