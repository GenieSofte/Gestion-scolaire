using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class FiliereConfiguration : IEntityTypeConfiguration<Filiere>
{
    public void Configure(EntityTypeBuilder<Filiere> builder)
    {
        builder.ToTable("filiere");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).HasColumnName("filiere_id");
        builder.Property(f => f.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(f => f.Nom).HasColumnName("nom").IsRequired().HasMaxLength(150);
        builder.Property(f => f.TypeFiliereId).HasColumnName("type_filiere_id").IsRequired();
        builder.Property(f => f.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(f => f.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(f => new { f.EtablissementId, f.TypeFiliereId });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(f => f.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TypeFiliere>().WithMany().HasForeignKey(f => f.TypeFiliereId).OnDelete(DeleteBehavior.Restrict);
    }
}
