using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class AppareilConfiguration : IEntityTypeConfiguration<Appareil>
{
    public void Configure(EntityTypeBuilder<Appareil> builder)
    {
        builder.ToTable("appareil");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("appareil_id");
        builder.Property(a => a.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(a => a.NomAppareil).HasColumnName("nom_appareil").IsRequired().HasMaxLength(150);
        builder.Property(a => a.TypeAppareil).HasColumnName("type_appareil").IsRequired().HasMaxLength(50);
        builder.Property(a => a.DerniereSync).HasColumnName("derniere_sync");
        builder.Property(a => a.EmpreinteMaterielle).HasColumnName("empreinte_materielle").HasMaxLength(128);
        builder.Property(a => a.StatutLicence).HasColumnName("statut_licence").HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(StatutLicenceAppareil.EnAttente);
        builder.Property(a => a.DateDebutAttente).HasColumnName("date_debut_attente");
        builder.Property(a => a.DateValidation).HasColumnName("date_validation");
        builder.Property(a => a.EmpreinteSecondaire).HasColumnName("empreinte_secondaire").HasMaxLength(128);
        builder.Property(a => a.StatutSecondaire).HasColumnName("statut_secondaire").HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(StatutLicenceAppareil.EnAttente);
        builder.Property(a => a.DateDebutAttenteSecondaire).HasColumnName("date_debut_attente_secondaire");
        builder.Property(a => a.DateValidationSecondaire).HasColumnName("date_validation_secondaire");
        builder.Property(a => a.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(a => a.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(a => a.EtablissementId);

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(a => a.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
