using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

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
        builder.Property(e => e.SeuilMoyennePassage).HasColumnName("seuil_moyenne_passage").HasColumnType("decimal(4,2)").IsRequired();
        builder.Property(e => e.DelaiJustificationAbsenceJours).HasColumnName("delai_justification_absence_jours").IsRequired();
        builder.Property(e => e.CapaciteMaxClasse).HasColumnName("capacite_max_classe").IsRequired();
        builder.Property(e => e.BlocageBulletinSiImpaye).HasColumnName("blocage_bulletin_si_impaye").IsRequired();
        builder.Property(e => e.GenerationMatriculeAutomatique).HasColumnName("generation_matricule_automatique").IsRequired();
        builder.Property(e => e.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(e => e.MaxAppareils).HasColumnName("max_appareils");
        builder.Property(e => e.EstSuspendu).HasColumnName("est_suspendu").IsRequired().HasDefaultValue(false);
        builder.Property(e => e.MotifSuspension).HasColumnName("motif_suspension").HasMaxLength(500);
        builder.Property(e => e.DateSuspension).HasColumnName("date_suspension");
        builder.Property(e => e.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(e => e.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Pays>().WithMany().HasForeignKey(e => e.PaysId).OnDelete(DeleteBehavior.Restrict);
    }
}
