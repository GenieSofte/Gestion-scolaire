using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class EnseignantMatiereConfiguration : IEntityTypeConfiguration<EnseignantMatiere>
{
    public void Configure(EntityTypeBuilder<EnseignantMatiere> builder)
    {
        builder.ToTable("enseignant_matiere");
        builder.HasKey(em => em.Id);
        builder.Property(em => em.Id).HasColumnName("enseignant_matiere_id");
        builder.Property(em => em.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(em => em.EnseignantId).HasColumnName("enseignant_id").IsRequired();
        builder.Property(em => em.MatiereId).HasColumnName("matiere_id").IsRequired();
        builder.Property(em => em.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(em => em.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(em => new { em.EnseignantId, em.MatiereId }).IsUnique();
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(em => em.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Enseignant>().WithMany().HasForeignKey(em => em.EnseignantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Matiere>().WithMany().HasForeignKey(em => em.MatiereId).OnDelete(DeleteBehavior.Restrict);
    }
}
