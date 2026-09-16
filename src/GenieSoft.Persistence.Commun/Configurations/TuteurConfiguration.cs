using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class TuteurConfiguration : IEntityTypeConfiguration<Tuteur>
{
    public void Configure(EntityTypeBuilder<Tuteur> builder)
    {
        builder.ToTable("tuteur");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("tuteur_id");
        builder.Property(t => t.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(t => t.Prenom).HasColumnName("prenom").IsRequired().HasMaxLength(100);
        builder.Property(t => t.Nom).HasColumnName("nom").IsRequired().HasMaxLength(100);
        builder.Property(t => t.LienParente).HasColumnName("lien_parente").HasMaxLength(50);
        builder.Property(t => t.TelephonePrincipal).HasColumnName("telephone_principal").IsRequired().HasMaxLength(20);
        builder.Property(t => t.TelephoneSecondaire).HasColumnName("telephone_secondaire").HasMaxLength(20);
        builder.Property(t => t.EstPayeur).HasColumnName("est_payeur").IsRequired();
        builder.Property(t => t.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(t => t.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(t => new { t.EtablissementId, t.TelephonePrincipal });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(t => t.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
