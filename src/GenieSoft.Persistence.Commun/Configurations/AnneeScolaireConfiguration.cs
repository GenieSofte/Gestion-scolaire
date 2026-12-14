using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class AnneeScolaireConfiguration : IEntityTypeConfiguration<AnneeScolaire>
{
    public void Configure(EntityTypeBuilder<AnneeScolaire> builder)
    {
        builder.ToTable("annee_scolaire");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("annee_scolaire_id");
        builder.Property(a => a.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(a => a.Libelle).HasColumnName("libelle").IsRequired().HasMaxLength(50);
        builder.Property(a => a.DateDebut).HasColumnName("date_debut").IsRequired();
        builder.Property(a => a.DateFin).HasColumnName("date_fin").IsRequired();
        builder.Property(a => a.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(a => a.RouverteLe).HasColumnName("rouverte_le");
        builder.Property(a => a.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(a => a.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(a => a.EtablissementId);
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(a => a.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
