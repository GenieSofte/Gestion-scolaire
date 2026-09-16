using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class StatutEnseignantConfiguration : IEntityTypeConfiguration<StatutEnseignant>
{
    public void Configure(EntityTypeBuilder<StatutEnseignant> builder)
    {
        builder.ToTable("statut_enseignant");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("statut_enseignant_id");
        builder.Property(s => s.Code).HasColumnName("code").IsRequired().HasMaxLength(50);
        builder.Property(s => s.Libelle).HasColumnName("libelle").IsRequired().HasMaxLength(100);
        builder.Property(s => s.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(s => s.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(s => s.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(s => s.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(s => s.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
