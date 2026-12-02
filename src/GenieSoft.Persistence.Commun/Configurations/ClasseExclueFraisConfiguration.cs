using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

/// <summary>Table <c>classe_exclue_frais</c> (Finances, Travail 1d) : classe qui ne reçoit pas un frais malgré le montant de son niveau.
/// Unique sans filtre : retirer puis remettre l'exclusion réutilise la même ligne.</summary>
public sealed class ClasseExclueFraisConfiguration : IEntityTypeConfiguration<ClasseExclueFrais>
{
    public void Configure(EntityTypeBuilder<ClasseExclueFrais> builder)
    {
        builder.ToTable("classe_exclue_frais");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("classe_exclue_frais_id");
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(c => c.TypeFraisId).HasColumnName("type_frais_id").IsRequired();
        builder.Property(c => c.ClasseId).HasColumnName("classe_id").IsRequired();
        builder.Property(c => c.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(c => c.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(c => new { c.EtablissementId, c.TypeFraisId, c.ClasseId }).IsUnique();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TypeFrais>().WithMany().HasForeignKey(c => c.TypeFraisId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(c => c.ClasseId).OnDelete(DeleteBehavior.Restrict);
    }
}
