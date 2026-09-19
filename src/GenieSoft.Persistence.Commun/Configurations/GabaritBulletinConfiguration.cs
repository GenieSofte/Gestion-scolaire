using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class GabaritBulletinConfiguration : IEntityTypeConfiguration<GabaritBulletin>
{
    public static readonly Guid IdGabaritSystemeParDefaut = Guid.Parse("00000000-0000-0000-0005-000000000001");

    public void Configure(EntityTypeBuilder<GabaritBulletin> builder)
    {
        builder.ToTable("gabarit_bulletin");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).HasColumnName("gabarit_id");
        builder.Property(g => g.Nom).HasColumnName("nom").IsRequired().HasMaxLength(150);
        builder.Property(g => g.EnteteHtml).HasColumnName("entete_html");
        builder.Property(g => g.PiedPageHtml).HasColumnName("pied_page_html");
        builder.Property(g => g.ConfigurationMisePage).HasColumnName("configuration_mise_page").HasColumnType("jsonb");
        builder.Property(g => g.ParDefaut).HasColumnName("par_defaut").IsRequired();
        builder.Property(g => g.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(g => g.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(g => g.ValidationAvantPublication).HasColumnName("validation_avant_publication").IsRequired();
        builder.Property(g => g.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(g => g.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(g => g.EtablissementId).IsUnique().HasFilter("par_defaut = true AND etablissement_id IS NOT NULL");

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(g => g.EtablissementId).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(new
        {
            Id = IdGabaritSystemeParDefaut,
            Nom = "Gabarit standard",
            EnteteHtml = (string?)null,
            PiedPageHtml = (string?)null,
            ConfigurationMisePage = (string?)null,
            ParDefaut = true,
            Systeme = true,
            EtablissementId = (Guid?)null,
            ValidationAvantPublication = false,
            DateCreation = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            DateModification = (DateTime?)null,
            EstSupprime = false,
            SupprimeLe = (DateTime?)null,
            SupprimeParId = (Guid?)null,
            HorodatagesChamps = "{}"
        });
    }
}
