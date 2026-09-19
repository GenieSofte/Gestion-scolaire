using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class JournalConflitConfiguration : IEntityTypeConfiguration<JournalConflit>
{
    public void Configure(EntityTypeBuilder<JournalConflit> builder)
    {
        builder.ToTable("journal_conflit");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("conflit_id");
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(c => c.NomTable).HasColumnName("nom_table").IsRequired().HasMaxLength(100);
        builder.Property(c => c.EnregistrementId).HasColumnName("enregistrement_id").IsRequired();
        builder.Property(c => c.AppareilSource1Id).HasColumnName("appareil_source_1");
        builder.Property(c => c.AppareilSource2Id).HasColumnName("appareil_source_2");
        builder.Property(c => c.DonneesConflit).HasColumnName("donnees_conflit").HasColumnType("jsonb");
        builder.Property(c => c.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(c => c.DetecteLe).HasColumnName("detecte_le").IsRequired();
        builder.Property(c => c.ResoluLe).HasColumnName("resolu_le");
        builder.Property(c => c.ResoluParId).HasColumnName("resolu_par");
        builder.Property(c => c.JournalAuditId).HasColumnName("journal_audit_id");
        builder.Ignore(c => c.DateCreation);
        builder.Property(c => c.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(c => new { c.EtablissementId, c.Statut });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Appareil>().WithMany().HasForeignKey(c => c.AppareilSource1Id).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Appareil>().WithMany().HasForeignKey(c => c.AppareilSource2Id).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(c => c.ResoluParId).OnDelete(DeleteBehavior.SetNull);
    }
}
