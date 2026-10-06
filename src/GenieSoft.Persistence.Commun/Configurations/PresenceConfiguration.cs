using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class PresenceConfiguration : IEntityTypeConfiguration<Presence>
{
    public void Configure(EntityTypeBuilder<Presence> builder)
    {
        builder.ToTable("presence");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("presence_id");
        builder.Property(p => p.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(p => p.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(p => p.ClasseId).HasColumnName("classe_id").IsRequired();
        builder.Property(p => p.Date).HasColumnName("date").IsRequired();
        builder.Property(p => p.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(p => p.MotifAbsenceId).HasColumnName("motif_absence_id");
        builder.Property(p => p.JustificationStatut).HasColumnName("justification_statut").HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.EnregistrePar).HasColumnName("enregistre_par");
        builder.Property(p => p.MatiereId).HasColumnName("matiere_id");
        builder.Property(p => p.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(p => p.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(p => new { p.EtablissementId, p.ClasseId, p.Date });
        builder.HasIndex(p => new { p.EleveId, p.Date });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(p => p.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(p => p.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(p => p.ClasseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MotifAbsence>().WithMany().HasForeignKey(p => p.MotifAbsenceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(p => p.EnregistrePar).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Matiere>().WithMany().HasForeignKey(p => p.MatiereId).OnDelete(DeleteBehavior.Restrict);
    }
}
