using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class ModePaiementConfiguration : IEntityTypeConfiguration<ModePaiement>
{
    public void Configure(EntityTypeBuilder<ModePaiement> builder)
    {
        builder.ToTable("mode_paiement");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("mode_paiement_id");
        builder.Property(m => m.Code).HasColumnName("code").IsRequired().HasMaxLength(50);
        builder.Property(m => m.Libelle).HasColumnName("libelle").IsRequired().HasMaxLength(150);
        builder.Property(m => m.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(m => m.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(m => m.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(m => m.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(m => m.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
