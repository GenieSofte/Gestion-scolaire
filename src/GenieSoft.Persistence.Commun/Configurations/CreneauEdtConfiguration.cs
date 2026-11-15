using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class CreneauEdtConfiguration : IEntityTypeConfiguration<CreneauEdt>
{
    public void Configure(EntityTypeBuilder<CreneauEdt> builder)
    {
        builder.ToTable("creneau_edt");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("creneau_id");
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(c => c.ClasseId).HasColumnName("classe_id").IsRequired();
        builder.Property(c => c.MatiereId).HasColumnName("matiere_id").IsRequired();
        builder.Property(c => c.EnseignantId).HasColumnName("enseignant_id").IsRequired();
        builder.Property(c => c.AnneeScolaireId).HasColumnName("annee_scolaire_id").IsRequired();
        builder.Property(c => c.JourSemaine).HasColumnName("jour_semaine").IsRequired();
        builder.Property(c => c.HeureDebut).HasColumnName("heure_debut").HasColumnType("time").IsRequired();
        builder.Property(c => c.HeureFin).HasColumnName("heure_fin").HasColumnType("time").IsRequired();
        builder.Property(c => c.Salle).HasColumnName("salle").HasMaxLength(100);
        builder.Property(c => c.PeriodeEdtId).HasColumnName("periode_edt_id");
        builder.Property(c => c.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(c => c.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(c => new { c.EtablissementId, c.ClasseId });
        builder.HasIndex(c => new { c.EnseignantId, c.JourSemaine });
        builder.HasIndex(c => c.PeriodeEdtId);

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(c => c.ClasseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Matiere>().WithMany().HasForeignKey(c => c.MatiereId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Enseignant>().WithMany().HasForeignKey(c => c.EnseignantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PeriodeEdt>().WithMany().HasForeignKey(c => c.PeriodeEdtId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AnneeScolaire>().WithMany().HasForeignKey(c => c.AnneeScolaireId).OnDelete(DeleteBehavior.Restrict);
    }
}
