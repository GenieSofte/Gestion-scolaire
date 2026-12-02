using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

/// <summary>Table <c>echeance_frais</c> (Finances, Travail 1d) : date limite d'un type de frais par période et par année.</summary>
public sealed class EcheanceFraisConfiguration : IEntityTypeConfiguration<EcheanceFrais>
{
    public void Configure(EntityTypeBuilder<EcheanceFrais> builder)
    {
        builder.ToTable("echeance_frais");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("echeance_frais_id");
        builder.Property(e => e.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(e => e.TypeFraisId).HasColumnName("type_frais_id").IsRequired();
        builder.Property(e => e.PeriodeFraisId).HasColumnName("periode_frais_id").IsRequired();
        builder.Property(e => e.AnneeScolaireId).HasColumnName("annee_scolaire_id").IsRequired();
        builder.Property(e => e.DateLimite).HasColumnName("date_limite").IsRequired();
        builder.Property(e => e.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(e => e.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(e => new { e.EtablissementId, e.TypeFraisId, e.PeriodeFraisId, e.AnneeScolaireId })
            .IsUnique()
            .HasFilter("est_supprime = FALSE")
            .HasDatabaseName("ux_echeance_frais_active");

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(e => e.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TypeFrais>().WithMany().HasForeignKey(e => e.TypeFraisId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PeriodeFrais>().WithMany().HasForeignKey(e => e.PeriodeFraisId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AnneeScolaire>().WithMany().HasForeignKey(e => e.AnneeScolaireId).OnDelete(DeleteBehavior.Restrict);
    }
}
