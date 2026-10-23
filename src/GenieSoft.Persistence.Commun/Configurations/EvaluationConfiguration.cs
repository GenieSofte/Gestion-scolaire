using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class EvaluationConfiguration : IEntityTypeConfiguration<Evaluation>
{
    public void Configure(EntityTypeBuilder<Evaluation> builder)
    {
        builder.ToTable("evaluation");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("evaluation_id");
        builder.Property(e => e.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(e => e.PeriodeId).HasColumnName("periode_id").IsRequired();
        builder.Property(e => e.ClasseId).HasColumnName("classe_id").IsRequired();
        builder.Property(e => e.MatiereId).HasColumnName("matiere_id").IsRequired();
        builder.Property(e => e.EnseignantId).HasColumnName("enseignant_id").IsRequired();
        builder.Property(e => e.TypeEvaluationId).HasColumnName("type_evaluation_id").IsRequired();
        builder.Property(e => e.Nom).HasColumnName("nom").IsRequired().HasMaxLength(150);
        builder.Property(e => e.NoteMaximale).HasColumnName("note_maximale").HasColumnType("decimal(5,2)");
        builder.Property(e => e.Coefficient).HasColumnName("coefficient").HasColumnType("decimal(5,2)");
        builder.Property(e => e.DateEvaluation).HasColumnName("date_evaluation").IsRequired();
        builder.Property(e => e.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(e => e.SoumisPar).HasColumnName("soumis_par");
        builder.Property(e => e.ValidePar).HasColumnName("valide_par");
        // Annulation (RAPPORT.md §120) : sans clé étrangère vers l'auteur, comme pour la synchronisation d'un compte pas encore reçu.
        builder.Property(e => e.Annulee).HasColumnName("annulee").IsRequired().HasDefaultValue(false);
        builder.Property(e => e.MotifAnnulation).HasColumnName("motif_annulation").HasMaxLength(250);
        builder.Property(e => e.AnnuleePar).HasColumnName("annulee_par");
        builder.Property(e => e.DateAnnulation).HasColumnName("date_annulation");
        builder.Property(e => e.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(e => e.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(e => new { e.EtablissementId, e.ClasseId, e.PeriodeId });
        builder.HasIndex(e => new { e.EtablissementId, e.Statut });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(e => e.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PeriodeNotation>().WithMany().HasForeignKey(e => e.PeriodeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(e => e.ClasseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Matiere>().WithMany().HasForeignKey(e => e.MatiereId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Enseignant>().WithMany().HasForeignKey(e => e.EnseignantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TypeEvaluation>().WithMany().HasForeignKey(e => e.TypeEvaluationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(e => e.SoumisPar).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(e => e.ValidePar).OnDelete(DeleteBehavior.SetNull);
    }
}
