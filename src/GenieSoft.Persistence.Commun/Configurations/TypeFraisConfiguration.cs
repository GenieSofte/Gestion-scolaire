using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class TypeFraisConfiguration : IEntityTypeConfiguration<TypeFrais>
{
    public void Configure(EntityTypeBuilder<TypeFrais> builder)
    {
        builder.ToTable("type_frais");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("type_frais_id");
        builder.Property(t => t.Nom).HasColumnName("nom").IsRequired().HasMaxLength(150);
        builder.Property(t => t.Code).HasColumnName("code").HasMaxLength(50);
        builder.Property(t => t.Obligatoire).HasColumnName("obligatoire").IsRequired();
        builder.Property(t => t.Recurrent).HasColumnName("recurrent").IsRequired();
        builder.Property(t => t.MontantDefaut).HasColumnName("montant_defaut").HasColumnType("decimal(12,2)");
        builder.Property(t => t.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(t => t.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(t => t.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(t => t.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(t => t.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
