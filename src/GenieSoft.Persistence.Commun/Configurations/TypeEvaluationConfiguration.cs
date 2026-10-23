using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class TypeEvaluationConfiguration : IEntityTypeConfiguration<TypeEvaluation>
{
    public void Configure(EntityTypeBuilder<TypeEvaluation> builder)
    {
        builder.ToTable("type_evaluation");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("type_evaluation_id");
        builder.Property(t => t.Code).HasColumnName("code").IsRequired().HasMaxLength(50);
        builder.Property(t => t.Libelle).HasColumnName("libelle").IsRequired().HasMaxLength(100);
        builder.Property(t => t.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(t => t.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(t => t.Categorie).HasColumnName("categorie").HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(CategorieEvaluation.Autre);
        builder.Property(t => t.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(t => t.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(t => t.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
