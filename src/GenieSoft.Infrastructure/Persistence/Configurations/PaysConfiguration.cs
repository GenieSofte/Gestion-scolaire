using GenieSoft.Domain.Entities;
using GenieSoft.Persistence.Commun.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

public sealed class PaysConfiguration : IEntityTypeConfiguration<Pays>
{
    public static readonly Guid IdNiger = Guid.Parse("00000000-0000-0000-0001-000000000001");
    private static readonly DateTime DateSeed = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>Première fiche du référentiel (RAPPORT.md §127.10). Les suivantes se créent depuis le dashboard de contrôle, sans code.</summary>
    public const string CouleursNiger = "#E05206;#FFFFFF;#0DB02B";

    public const string RegionsNiger = "Agadez\nDiffa\nDosso\nMaradi\nNiamey\nTahoua\nTillabéri\nZinder";

    public void Configure(EntityTypeBuilder<Pays> builder)
    {
        builder.ToTable("pays");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("pays_id");
        builder.Property(p => p.Code).HasColumnName("code").IsRequired().HasMaxLength(10);
        builder.HasIndex(p => p.Code).IsUnique();
        builder.Property(p => p.Nom).HasColumnName("nom").IsRequired().HasMaxLength(Pays.LongueurNom);
        builder.Property(p => p.IntituleEtat).HasColumnName("intitule_etat").IsRequired().HasMaxLength(Pays.LongueurIntituleEtat);
        builder.Property(p => p.DeviseNationale).HasColumnName("devise_nationale").HasMaxLength(Pays.LongueurDeviseNationale);
        builder.Property(p => p.CouleursDrapeau).HasColumnName("couleurs_drapeau").HasMaxLength(EtablissementConfiguration.LongueurCouleurs);
        builder.Property(p => p.MinistereEducation).HasColumnName("ministere_education").IsRequired().HasMaxLength(Pays.LongueurMinistere);
        builder.Property(p => p.MinistereEnseignementProfessionnel).HasColumnName("ministere_enseignement_professionnel").HasMaxLength(Pays.LongueurMinistere);
        builder.Property(p => p.LibelleDirectionRegionale).HasColumnName("libelle_direction_regionale")
            .HasMaxLength(Pays.LongueurLibelleDirectionRegionale);
        builder.Property(p => p.Regions).HasColumnName("regions").HasMaxLength(EtablissementConfiguration.LongueurRegions);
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
            IntituleEtat = "République du Niger",
            DeviseNationale = (string?)"Fraternité – Travail – Progrès",
            CouleursDrapeau = (string?)CouleursNiger,
            LibelleDirectionRegionale = (string?)"D.R.E.S",
            Regions = (string?)RegionsNiger,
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
