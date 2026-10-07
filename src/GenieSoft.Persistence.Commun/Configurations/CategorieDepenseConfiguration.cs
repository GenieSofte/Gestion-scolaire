using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class CategorieDepenseConfiguration : IEntityTypeConfiguration<CategorieDepense>
{
    public void Configure(EntityTypeBuilder<CategorieDepense> builder)
    {
        builder.ToTable("categorie_depense");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("categorie_depense_id");
        builder.Property(c => c.Nom).HasColumnName("nom").IsRequired().HasMaxLength(150);
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(c => c.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(c => c.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(c => c.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
