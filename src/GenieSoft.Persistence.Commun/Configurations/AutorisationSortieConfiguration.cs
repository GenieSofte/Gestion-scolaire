using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class AutorisationSortieConfiguration : IEntityTypeConfiguration<AutorisationSortie>
{
    public void Configure(EntityTypeBuilder<AutorisationSortie> builder)
    {
        builder.ToTable("autorisation_sortie");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("autorisation_id");
        builder.Property(a => a.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(a => a.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(a => a.Date).HasColumnName("date").IsRequired();
        builder.Property(a => a.HeureDebut).HasColumnName("heure_debut").HasColumnType("time");
        builder.Property(a => a.HeureFin).HasColumnName("heure_fin").HasColumnType("time");
        builder.Property(a => a.Motif).HasColumnName("motif").HasMaxLength(500);
        builder.Property(a => a.NomPersonneAutorisee).HasColumnName("nom_personne_autorisee").IsRequired().HasMaxLength(150);
        builder.Property(a => a.TelephonePersonneAutorisee).HasColumnName("telephone_personne_autorisee").HasMaxLength(30);
        builder.Property(a => a.ConsentementParentPapier).HasColumnName("consentement_parent_papier").IsRequired();
        builder.Property(a => a.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(a => a.EnregistrePar).HasColumnName("enregistre_par");
        builder.Property(a => a.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(a => a.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(a => new { a.EtablissementId, a.EleveId, a.Date });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(a => a.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(a => a.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(a => a.EnregistrePar).OnDelete(DeleteBehavior.SetNull);
    }
}
