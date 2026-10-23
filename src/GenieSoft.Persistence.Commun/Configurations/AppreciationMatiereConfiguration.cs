using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

/// <summary>Table <c>appreciation_matiere</c> (RAPPORT.md §121) : l'appréciation d'un enseignant sur un élève dans sa matière, pour une période. L'index sur
/// (élève, matière, période) n'est volontairement PAS unique : deux postes hors ligne peuvent chacun créer la ligne, et un refus à la synchronisation
/// mettrait l'un des deux en quarantaine ; le service local lit alors la plus récente.</summary>
public sealed class AppreciationMatiereConfiguration : IEntityTypeConfiguration<AppreciationMatiere>
{
    public void Configure(EntityTypeBuilder<AppreciationMatiere> builder)
    {
        builder.ToTable("appreciation_matiere");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("appreciation_matiere_id");
        builder.Property(a => a.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(a => a.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(a => a.MatiereId).HasColumnName("matiere_id").IsRequired();
        builder.Property(a => a.PeriodeId).HasColumnName("periode_id").IsRequired();
        builder.Property(a => a.Texte).HasColumnName("texte").IsRequired().HasMaxLength(200);
        builder.Property(a => a.AuteurId).HasColumnName("auteur_id");
        builder.Property(a => a.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(a => a.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(a => new { a.PeriodeId, a.MatiereId, a.EleveId });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(a => a.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(a => a.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Matiere>().WithMany().HasForeignKey(a => a.MatiereId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PeriodeNotation>().WithMany().HasForeignKey(a => a.PeriodeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(a => a.AuteurId).OnDelete(DeleteBehavior.Restrict);
    }
}
