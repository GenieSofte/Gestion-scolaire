using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class InscriptionConfiguration : IEntityTypeConfiguration<Inscription>
{
    public void Configure(EntityTypeBuilder<Inscription> builder)
    {
        builder.ToTable("inscription");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).HasColumnName("inscription_id");
        builder.Property(i => i.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(i => i.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(i => i.AnneeScolaireId).HasColumnName("annee_scolaire_id").IsRequired();
        builder.Property(i => i.ClasseId).HasColumnName("classe_id").IsRequired();
        builder.Property(i => i.TypeInscription).HasColumnName("type_inscription").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(i => i.StatutInscription).HasColumnName("statut_inscription").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(i => i.DateValidation).HasColumnName("date_validation");
        builder.Property(i => i.ValidePar).HasColumnName("valide_par");
        builder.Property(i => i.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(i => i.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(i => new { i.EtablissementId, i.ClasseId });
        builder.HasIndex(i => new { i.EleveId, i.AnneeScolaireId });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(i => i.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(i => i.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AnneeScolaire>().WithMany().HasForeignKey(i => i.AnneeScolaireId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(i => i.ClasseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(i => i.ValidePar).OnDelete(DeleteBehavior.SetNull);
    }
}
