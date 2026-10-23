using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class NoteConfiguration : IEntityTypeConfiguration<Note>
{
    public void Configure(EntityTypeBuilder<Note> builder)
    {
        builder.ToTable("note");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).HasColumnName("note_id");
        builder.Property(n => n.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(n => n.EvaluationId).HasColumnName("evaluation_id").IsRequired();
        builder.Property(n => n.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(n => n.Valeur).HasColumnName("note").HasColumnType("decimal(5,2)");
        builder.Property(n => n.Absent).HasColumnName("absent").IsRequired();
        builder.Property(n => n.CreePar).HasColumnName("cree_par");
        builder.Property(n => n.ModifiePar).HasColumnName("modifie_par");
        // Neutralisation (RAPPORT.md §120) : sans clé étrangère vers l'auteur, comme pour la synchronisation d'un compte pas encore reçu.
        builder.Property(n => n.Neutralisee).HasColumnName("neutralisee").IsRequired().HasDefaultValue(false);
        builder.Property(n => n.MotifNeutralisation).HasColumnName("motif_neutralisation").HasMaxLength(250);
        builder.Property(n => n.NeutraliseePar).HasColumnName("neutralisee_par");
        builder.Property(n => n.DateNeutralisation).HasColumnName("date_neutralisation");
        builder.Property(n => n.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(n => n.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(n => new { n.EtablissementId, n.EleveId });
        builder.HasIndex(n => new { n.EvaluationId, n.EleveId }).IsUnique();
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(n => n.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Evaluation>().WithMany().HasForeignKey(n => n.EvaluationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(n => n.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(n => n.CreePar).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(n => n.ModifiePar).OnDelete(DeleteBehavior.SetNull);
    }
}
