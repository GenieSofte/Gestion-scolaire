using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class CoefficientMatiereConfiguration : IEntityTypeConfiguration<CoefficientMatiere>
{
    public void Configure(EntityTypeBuilder<CoefficientMatiere> builder)
    {
        builder.ToTable("coefficient_matiere");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("coefficient_id");
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(c => c.MatiereId).HasColumnName("matiere_id").IsRequired();
        builder.Property(c => c.NiveauClasseId).HasColumnName("niveau_classe_id").IsRequired();
        builder.Property(c => c.AnneeScolaireId).HasColumnName("annee_scolaire_id").IsRequired();
        builder.Property(c => c.Coefficient).HasColumnName("coefficient").HasColumnType("decimal(5,2)").IsRequired();
        builder.Property(c => c.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(c => c.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(c => new { c.MatiereId, c.NiveauClasseId, c.AnneeScolaireId }).IsUnique();
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Matiere>().WithMany().HasForeignKey(c => c.MatiereId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<NiveauClasse>().WithMany().HasForeignKey(c => c.NiveauClasseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AnneeScolaire>().WithMany().HasForeignKey(c => c.AnneeScolaireId).OnDelete(DeleteBehavior.Restrict);
    }
}
