using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class MotifAbsenceConfiguration : IEntityTypeConfiguration<MotifAbsence>
{
    public void Configure(EntityTypeBuilder<MotifAbsence> builder)
    {
        builder.ToTable("motif_absence");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("motif_absence_id");
        builder.Property(m => m.Code).HasColumnName("code").IsRequired().HasMaxLength(50);
        builder.Property(m => m.Libelle).HasColumnName("libelle").IsRequired().HasMaxLength(150);
        builder.Property(m => m.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(m => m.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(m => m.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(m => m.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(m => m.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
