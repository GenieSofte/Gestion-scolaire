using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class HistoriquePresenceConfiguration : IEntityTypeConfiguration<HistoriquePresence>
{
    public void Configure(EntityTypeBuilder<HistoriquePresence> builder)
    {
        builder.ToTable("historique_presence");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).HasColumnName("historique_presence_id");
        builder.Property(h => h.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(h => h.PresenceId).HasColumnName("presence_id").IsRequired();
        builder.Property(h => h.TypeAction).HasColumnName("type_action").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(h => h.AncienStatut).HasColumnName("ancien_statut").HasConversion<string>().HasMaxLength(20);
        builder.Property(h => h.NouveauStatut).HasColumnName("nouveau_statut").HasConversion<string>().HasMaxLength(20);
        builder.Property(h => h.AncienMotifAbsenceId).HasColumnName("ancien_motif_absence_id");
        builder.Property(h => h.NouveauMotifAbsenceId).HasColumnName("nouveau_motif_absence_id");
        builder.Property(h => h.AncienneJustification).HasColumnName("ancienne_justification").HasConversion<string>().HasMaxLength(20);
        builder.Property(h => h.NouvelleJustification).HasColumnName("nouvelle_justification").HasConversion<string>().HasMaxLength(20);
        builder.Property(h => h.ModifiePar).HasColumnName("modifie_par");
        builder.Property(h => h.DateAction).HasColumnName("date_action").IsRequired();
        builder.Property(h => h.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(h => h.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(h => new { h.PresenceId, h.DateAction });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(h => h.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Presence>().WithMany().HasForeignKey(h => h.PresenceId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(h => h.ModifiePar).OnDelete(DeleteBehavior.SetNull);
    }
}
