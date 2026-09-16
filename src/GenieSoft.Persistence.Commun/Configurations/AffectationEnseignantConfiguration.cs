using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class AffectationEnseignantConfiguration : IEntityTypeConfiguration<AffectationEnseignant>
{
    public void Configure(EntityTypeBuilder<AffectationEnseignant> builder)
    {
        builder.ToTable("affectation_enseignant");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("affectation_id");
        builder.Property(a => a.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(a => a.EnseignantId).HasColumnName("enseignant_id").IsRequired();
        builder.Property(a => a.ClasseId).HasColumnName("classe_id").IsRequired();
        builder.Property(a => a.MatiereId).HasColumnName("matiere_id").IsRequired();
        builder.Property(a => a.AnneeScolaireId).HasColumnName("annee_scolaire_id").IsRequired();
        builder.Property(a => a.Coefficient).HasColumnName("coefficient").HasColumnType("decimal(5,2)");
        builder.Property(a => a.HeuresParSemaine).HasColumnName("heures_par_semaine").HasColumnType("decimal(5,2)");
        builder.Property(a => a.ProfesseurPrincipal).HasColumnName("professeur_principal").IsRequired();
        builder.Property(a => a.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(a => a.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(a => new { a.EnseignantId, a.AnneeScolaireId });
        builder.HasIndex(a => new { a.ClasseId, a.MatiereId });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(a => a.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Enseignant>().WithMany().HasForeignKey(a => a.EnseignantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(a => a.ClasseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Matiere>().WithMany().HasForeignKey(a => a.MatiereId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AnneeScolaire>().WithMany().HasForeignKey(a => a.AnneeScolaireId).OnDelete(DeleteBehavior.Restrict);
    }
}
