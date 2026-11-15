using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class PeriodeEdtConfiguration : IEntityTypeConfiguration<PeriodeEdt>
{
    public void Configure(EntityTypeBuilder<PeriodeEdt> builder)
    {
        builder.ToTable("periode_edt");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("periode_edt_id");
        builder.Property(p => p.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(p => p.ClasseId).HasColumnName("classe_id").IsRequired();
        builder.Property(p => p.AnneeScolaireId).HasColumnName("annee_scolaire_id").IsRequired();
        builder.Property(p => p.DateDebut).HasColumnName("date_debut").IsRequired();
        builder.Property(p => p.DateFin).HasColumnName("date_fin").IsRequired();
        builder.Property(p => p.Libelle).HasColumnName("libelle").HasMaxLength(100);
        builder.Property(p => p.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(p => p.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(p => new { p.EtablissementId, p.ClasseId, p.DateDebut });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(p => p.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(p => p.ClasseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AnneeScolaire>().WithMany().HasForeignKey(p => p.AnneeScolaireId).OnDelete(DeleteBehavior.Restrict);
    }
}
