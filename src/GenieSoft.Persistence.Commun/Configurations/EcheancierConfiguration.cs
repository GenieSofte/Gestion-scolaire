using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class EcheancierConfiguration : IEntityTypeConfiguration<Echeancier>
{
    public void Configure(EntityTypeBuilder<Echeancier> builder)
    {
        builder.ToTable("echeancier");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("echeancier_id");
        builder.Property(e => e.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(e => e.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(e => e.TypeFraisId).HasColumnName("type_frais_id").IsRequired();
        builder.Property(e => e.PeriodeFraisId).HasColumnName("periode_frais_id").IsRequired();
        builder.Property(e => e.AnneeScolaireId).HasColumnName("annee_scolaire_id");
        builder.Property(e => e.MontantTotal).HasColumnName("montant_total").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(e => e.Echeance).HasColumnName("echeance");
        builder.Property(e => e.MontantPaye).HasColumnName("montant_paye").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(e => e.Solde).HasColumnName("solde").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(e => e.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(e => e.MontantReduction).HasColumnName("montant_reduction").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(e => e.MotifReduction).HasColumnName("motif_reduction").HasMaxLength(250);
        builder.Property(e => e.PourcentageReduction).HasColumnName("pourcentage_reduction").HasColumnType("decimal(5,2)");
        builder.Property(e => e.Etat).HasColumnName("etat").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(e => e.MotifEtat).HasColumnName("motif_etat").HasMaxLength(250);
        builder.Property(e => e.EtatChangeLe).HasColumnName("etat_change_le");
        builder.Property(e => e.EtatChangePar).HasColumnName("etat_change_par");
        builder.Property(e => e.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(e => e.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(e => new { e.EtablissementId, e.EleveId });
        builder.HasIndex(e => new { e.EtablissementId, e.Statut });
        builder.HasIndex(e => new { e.EtablissementId, e.AnneeScolaireId });
        // Finances, Travail 1a : la base elle-même refuse un second frais actif identique (élève × type × période × année), même si un
        // contrôle du code est contourné. FALSE est compris par PostgreSQL et SQLite.
        builder.HasIndex(e => new { e.EtablissementId, e.EleveId, e.TypeFraisId, e.PeriodeFraisId, e.AnneeScolaireId })
            .IsUnique()
            .HasFilter("est_supprime = FALSE")
            .HasDatabaseName("ux_echeancier_frais_actif");

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(e => e.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(e => e.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TypeFrais>().WithMany().HasForeignKey(e => e.TypeFraisId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PeriodeFrais>().WithMany().HasForeignKey(e => e.PeriodeFraisId).OnDelete(DeleteBehavior.Restrict);
    }
}
