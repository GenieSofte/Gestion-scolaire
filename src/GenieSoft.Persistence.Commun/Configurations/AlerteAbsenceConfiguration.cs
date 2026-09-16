using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class AlerteAbsenceConfiguration : IEntityTypeConfiguration<AlerteAbsence>
{
    public void Configure(EntityTypeBuilder<AlerteAbsence> builder)
    {
        builder.ToTable("alerte_absence");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("alerte_id");
        builder.Property(a => a.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(a => a.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(a => a.TypeAlerte).HasColumnName("type_alerte").HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(a => a.SeuilAtteint).HasColumnName("seuil_atteint");
        builder.Property(a => a.Message).HasColumnName("message").HasMaxLength(500);
        builder.Property(a => a.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(a => a.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(a => a.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(a => new { a.EtablissementId, a.Statut });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(a => a.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(a => a.EleveId).OnDelete(DeleteBehavior.Restrict);
    }
}
