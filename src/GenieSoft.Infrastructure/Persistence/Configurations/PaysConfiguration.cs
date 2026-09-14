using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

public sealed class PaysConfiguration : IEntityTypeConfiguration<Pays>
{
    public static readonly Guid IdNiger = Guid.Parse("00000000-0000-0000-0001-000000000001");
    private static readonly DateTime DateSeed = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<Pays> builder)
    {
        builder.ToTable("pays");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("pays_id");
        builder.Property(p => p.Code).HasColumnName("code").IsRequired().HasMaxLength(10);
        builder.HasIndex(p => p.Code).IsUnique();
        builder.Property(p => p.Nom).HasColumnName("nom").IsRequired().HasMaxLength(100);
        builder.Property(p => p.MinistereEducation).HasColumnName("ministere_education").IsRequired().HasMaxLength(200);
        builder.Property(p => p.MinistereEnseignementProfessionnel).HasColumnName("ministere_enseignement_professionnel").HasMaxLength(200);
        builder.Property(p => p.Devise).HasColumnName("devise").IsRequired().HasMaxLength(10);
        builder.Property(p => p.LangueOfficielle).HasColumnName("langue_officielle").IsRequired().HasMaxLength(50);
        builder.Property(p => p.OrganismeExamens).HasColumnName("organisme_examens").HasMaxLength(100);
        builder.Property(p => p.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(p => p.DateModification).HasColumnName("date_modification");

        builder.HasData(new
        {
            Id = IdNiger,
            Code = "NE",
            Nom = "Niger",
            MinistereEducation = "Ministère de l'Éducation Nationale",
            MinistereEnseignementProfessionnel = (string?)"Ministère de l'Enseignement Professionnel et Technique",
            Devise = "XOF",
            LangueOfficielle = "Français",
            OrganismeExamens = (string?)"OBEECS",
            DateCreation = DateSeed,
            DateModification = (DateTime?)null
        });
    }
}
