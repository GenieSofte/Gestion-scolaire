using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class TypeFiliereConfiguration : IEntityTypeConfiguration<TypeFiliere>
{
    public void Configure(EntityTypeBuilder<TypeFiliere> builder)
    {
        builder.ToTable("type_filiere");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("type_filiere_id");
        builder.Property(t => t.Code).HasColumnName("code").IsRequired().HasMaxLength(50);
        builder.Property(t => t.Nom).HasColumnName("nom").IsRequired().HasMaxLength(100);
        builder.Property(t => t.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(t => t.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(t => t.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(t => t.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(t => t.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
