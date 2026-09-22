using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class ClasseConfiguration : IEntityTypeConfiguration<Classe>
{
    public void Configure(EntityTypeBuilder<Classe> builder)
    {
        builder.ToTable("classe");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("classe_id");
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(c => c.Nom).HasColumnName("nom").IsRequired().HasMaxLength(100);
        builder.Property(c => c.NiveauClasseId).HasColumnName("niveau_classe_id").IsRequired();
        builder.Property(c => c.FiliereId).HasColumnName("filiere_id");
        builder.Property(c => c.AnneeScolaireId).HasColumnName("annee_scolaire_id").IsRequired();
        builder.Property(c => c.Capacite).HasColumnName("capacite");
        builder.Property(c => c.Salle).HasColumnName("salle").HasMaxLength(100);
        builder.Property(c => c.Cycle).HasColumnName("cycle").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(c => c.TypeEnseignement).HasColumnName("type_enseignement").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(c => c.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(c => c.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(c => new { c.EtablissementId, c.AnneeScolaireId });
        builder.HasIndex(c => new { c.EtablissementId, c.NiveauClasseId });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<NiveauClasse>().WithMany().HasForeignKey(c => c.NiveauClasseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Filiere>().WithMany().HasForeignKey(c => c.FiliereId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AnneeScolaire>().WithMany().HasForeignKey(c => c.AnneeScolaireId).OnDelete(DeleteBehavior.Restrict);
    }
}
