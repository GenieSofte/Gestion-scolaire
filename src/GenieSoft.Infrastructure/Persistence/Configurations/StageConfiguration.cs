using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

public sealed class StageConfiguration : IEntityTypeConfiguration<Stage>
{
    public void Configure(EntityTypeBuilder<Stage> builder)
    {
        builder.ToTable("stage");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("stage_id");
        builder.Property(s => s.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(s => s.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(s => s.ClasseId).HasColumnName("classe_id").IsRequired();
        builder.Property(s => s.AnneeScolaireId).HasColumnName("annee_scolaire_id").IsRequired();
        builder.Property(s => s.NomEntreprise).HasColumnName("nom_entreprise").HasMaxLength(200).IsRequired();
        builder.Property(s => s.AdresseEntreprise).HasColumnName("adresse_entreprise").HasMaxLength(300);
        builder.Property(s => s.ThemeStage).HasColumnName("theme_stage").HasMaxLength(300).IsRequired();
        builder.Property(s => s.EnseignantTuteurId).HasColumnName("enseignant_tuteur_id").IsRequired();
        builder.Property(s => s.NomMaitreStage).HasColumnName("nom_maitre_stage").HasMaxLength(200).IsRequired();
        builder.Property(s => s.TelephoneMaitreStage).HasColumnName("telephone_maitre_stage").HasMaxLength(30);
        builder.Property(s => s.EmailMaitreStage).HasColumnName("email_maitre_stage").HasMaxLength(200);
        builder.Property(s => s.DateDebut).HasColumnName("date_debut").IsRequired();
        builder.Property(s => s.DateFin).HasColumnName("date_fin").IsRequired();
        builder.Property(s => s.NoteFinale).HasColumnName("note_finale").HasColumnType("decimal(6,2)");
        builder.Property(s => s.NoteSur).HasColumnName("note_sur").HasColumnType("decimal(6,2)").IsRequired();
        builder.Property(s => s.Appreciation).HasColumnName("appreciation").HasMaxLength(2000);
        builder.Property(s => s.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(s => s.DateModification).HasColumnName("date_modification");
        builder.Property(s => s.EstSupprime).HasColumnName("est_supprime").IsRequired().HasDefaultValue(false);

        builder.HasIndex(s => new { s.EtablissementId, s.EleveId });
        builder.HasIndex(s => new { s.EtablissementId, s.ClasseId });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(s => s.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(s => s.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(s => s.ClasseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AnneeScolaire>().WithMany().HasForeignKey(s => s.AnneeScolaireId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Enseignant>().WithMany().HasForeignKey(s => s.EnseignantTuteurId).OnDelete(DeleteBehavior.Restrict);
    }
}
