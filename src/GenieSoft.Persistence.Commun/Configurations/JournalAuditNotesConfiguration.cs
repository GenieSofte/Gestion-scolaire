using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class JournalAuditNotesConfiguration : IEntityTypeConfiguration<JournalAuditNotes>
{
    public void Configure(EntityTypeBuilder<JournalAuditNotes> builder)
    {
        builder.ToTable("journal_audit_notes");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).HasColumnName("journal_id");
        builder.Property(j => j.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(j => j.NoteId).HasColumnName("note_id").IsRequired();
        builder.Property(j => j.Action).HasColumnName("action").IsRequired().HasMaxLength(50);
        builder.Property(j => j.AncienneValeur).HasColumnName("ancienne_valeur").HasColumnType("decimal(5,2)");
        builder.Property(j => j.NouvelleValeur).HasColumnName("nouvelle_valeur").HasColumnType("decimal(5,2)");
        builder.Property(j => j.Motif).HasColumnName("motif").HasMaxLength(500);
        builder.Property(j => j.EffectuePar).HasColumnName("effectue_par").IsRequired();
        builder.Property(j => j.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Ignore(j => j.DateModification);
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(j => j.NoteId);
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(j => j.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Note>().WithMany().HasForeignKey(j => j.NoteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(j => j.EffectuePar).OnDelete(DeleteBehavior.Restrict);
    }
}
