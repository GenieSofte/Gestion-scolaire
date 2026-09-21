using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

public sealed class PeriodeNotationConfiguration : IEntityTypeConfiguration<PeriodeNotation>
{
    public void Configure(EntityTypeBuilder<PeriodeNotation> builder)
    {
        builder.ToTable("periode_notation");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("periode_id");
        builder.Property(p => p.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(p => p.AnneeScolaireId).HasColumnName("annee_scolaire_id").IsRequired();
        builder.Property(p => p.Nom).HasColumnName("nom").IsRequired().HasMaxLength(50);
        builder.Property(p => p.DateDebut).HasColumnName("date_debut").IsRequired();
        builder.Property(p => p.DateFin).HasColumnName("date_fin").IsRequired();
        builder.Property(p => p.Cloturee).HasColumnName("cloturee").IsRequired();
        builder.Property(p => p.EnCours).HasColumnName("en_cours").IsRequired();
        builder.Property(p => p.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(p => p.DateModification).HasColumnName("date_modification");
        // EstSupprime seul (pas les 3 autres colonnes de synchronisation) : voir
        // GenieSoftDbContext.EntitesArchivablesSansSynchronisation.
        builder.Property(p => p.EstSupprime).HasColumnName("est_supprime").IsRequired().HasDefaultValue(false);

        builder.HasIndex(p => new { p.EtablissementId, p.AnneeScolaireId });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(p => p.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AnneeScolaire>().WithMany().HasForeignKey(p => p.AnneeScolaireId).OnDelete(DeleteBehavior.Restrict);
    }
}
