using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

public sealed class GrilleTarifaireConfiguration : IEntityTypeConfiguration<GrilleTarifaire>
{
    public void Configure(EntityTypeBuilder<GrilleTarifaire> builder)
    {
        builder.ToTable("grille_tarifaire");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).HasColumnName("grille_tarifaire_id");
        builder.Property(g => g.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(g => g.TypeFraisId).HasColumnName("type_frais_id").IsRequired();
        builder.Property(g => g.PeriodeFraisId).HasColumnName("periode_frais_id").IsRequired();
        builder.Property(g => g.Secteur).HasColumnName("secteur").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(g => g.TypeEnseignement).HasColumnName("type_enseignement").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(g => g.Montant).HasColumnName("montant").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(g => g.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(g => g.DateModification).HasColumnName("date_modification");
        // EstSupprime seul (pas les 3 autres colonnes de synchronisation) : voir
        // GenieSoftDbContext.EntitesArchivablesSansSynchronisation.
        builder.Property(g => g.EstSupprime).HasColumnName("est_supprime").IsRequired().HasDefaultValue(false);

        // Filtrée sur est_supprime=false : sans ce filtre, archiver une grille puis en
        // recréer une avec la même combinaison violerait l'index unique alors que
        // ObtenirParCombinaisonAsync (filtré lui aussi) ne la verrait plus comme un doublon.
        builder.HasIndex(g => new { g.EtablissementId, g.TypeFraisId, g.PeriodeFraisId, g.Secteur, g.TypeEnseignement })
            .IsUnique()
            .HasFilter("est_supprime = false");

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(g => g.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TypeFrais>().WithMany().HasForeignKey(g => g.TypeFraisId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PeriodeFrais>().WithMany().HasForeignKey(g => g.PeriodeFraisId).OnDelete(DeleteBehavior.Restrict);
    }
}
