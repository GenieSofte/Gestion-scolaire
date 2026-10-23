using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class NiveauClasseConfiguration : IEntityTypeConfiguration<NiveauClasse>
{
    public void Configure(EntityTypeBuilder<NiveauClasse> builder)
    {
        builder.ToTable("niveau_classe");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).HasColumnName("niveau_classe_id");
        builder.Property(n => n.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(n => n.Nom).HasColumnName("nom").IsRequired().HasMaxLength(50);
        builder.Property(n => n.Cycle).HasColumnName("cycle").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(n => n.TypeExamenAssocie).HasColumnName("type_examen_associe").HasConversion<string>().HasMaxLength(20);
        builder.Property(n => n.ModeleBulletinId).HasColumnName("modele_bulletin_id");
        builder.Property(n => n.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(n => n.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(n => new { n.EtablissementId, n.Cycle });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(n => n.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
