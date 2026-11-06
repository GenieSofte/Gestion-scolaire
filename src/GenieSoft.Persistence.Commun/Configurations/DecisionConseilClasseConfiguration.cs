using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

/// <summary>Table <c>decision_conseil_classe</c> (RAPPORT.md §121) : ce que le conseil de classe a décidé pour un élève, une classe et une période. Comme pour
/// <c>appreciation_matiere</c>, l'index sur (période, classe, élève) n'est volontairement PAS unique (deux postes hors ligne peuvent créer la même ligne).</summary>
public sealed class DecisionConseilClasseConfiguration : IEntityTypeConfiguration<DecisionConseilClasse>
{
    public void Configure(EntityTypeBuilder<DecisionConseilClasse> builder)
    {
        builder.ToTable("decision_conseil_classe");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("decision_conseil_classe_id");
        builder.Property(d => d.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(d => d.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(d => d.ClasseId).HasColumnName("classe_id").IsRequired();
        builder.Property(d => d.PeriodeId).HasColumnName("periode_id").IsRequired();
        builder.Property(d => d.Conduite).HasColumnName("conduite").HasMaxLength(80);
        builder.Property(d => d.Travail).HasColumnName("travail").HasMaxLength(80);
        builder.Property(d => d.Distinction).HasColumnName("distinction").HasMaxLength(80);
        builder.Property(d => d.Decision).HasColumnName("decision").HasMaxLength(80);
        builder.Property(d => d.AppreciationGenerale).HasColumnName("appreciation_generale").HasMaxLength(300);
        builder.Property(d => d.MotifEcart).HasColumnName("motif_ecart").HasMaxLength(300);
        builder.Property(d => d.NoteConduite).HasColumnName("note_conduite").HasColumnType("decimal(4,2)");
        builder.Property(d => d.MotifConduite).HasColumnName("motif_conduite").HasMaxLength(200);
        builder.Property(d => d.AuteurId).HasColumnName("auteur_id");
        builder.Property(d => d.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(d => d.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(d => new { d.PeriodeId, d.ClasseId, d.EleveId });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(d => d.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(d => d.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(d => d.ClasseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PeriodeNotation>().WithMany().HasForeignKey(d => d.PeriodeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(d => d.AuteurId).OnDelete(DeleteBehavior.Restrict);
    }
}
