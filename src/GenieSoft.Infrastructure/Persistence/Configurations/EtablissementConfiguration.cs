using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

public sealed class EtablissementConfiguration : IEntityTypeConfiguration<Etablissement>
{
    public void Configure(EntityTypeBuilder<Etablissement> builder)
    {
        builder.ToTable("etablissement");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("etablissement_id");
        builder.Property(e => e.PaysId).HasColumnName("pays_id").IsRequired();
        builder.Property(e => e.Nom).HasColumnName("nom").IsRequired().HasMaxLength(200);
        builder.Property(e => e.Secteur).HasColumnName("secteur").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(e => e.Ville).HasColumnName("ville").HasMaxLength(100);
        builder.Property(e => e.Region).HasColumnName("region").HasMaxLength(100);
        builder.Property(e => e.Actif).HasColumnName("actif").IsRequired();
        builder.Property(e => e.LogoUrl).HasColumnName("logo_url");
        builder.Property(e => e.Telephone).HasColumnName("telephone").HasMaxLength(30);
        builder.Property(e => e.Email).HasColumnName("email").HasMaxLength(200);
        builder.Property(e => e.NomSignataire).HasColumnName("nom_signataire").HasMaxLength(200);
        builder.Property(e => e.FonctionSignataire).HasColumnName("fonction_signataire").HasMaxLength(200);
        builder.Property(e => e.NumeroAgrement).HasColumnName("numero_agrement").HasMaxLength(100);
        builder.Property(e => e.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(e => e.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(e => e.DateModification).HasColumnName("date_modification");

        builder.HasOne<Pays>().WithMany().HasForeignKey(e => e.PaysId).OnDelete(DeleteBehavior.Restrict);
    }
}
