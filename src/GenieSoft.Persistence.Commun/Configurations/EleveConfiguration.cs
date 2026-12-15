using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class EleveConfiguration : IEntityTypeConfiguration<Eleve>
{
    public void Configure(EntityTypeBuilder<Eleve> builder)
    {
        builder.ToTable("eleve");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("eleve_id");
        builder.Property(e => e.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(e => e.NumeroMatricule).HasColumnName("numero_matricule").HasMaxLength(50); // facultatif (§221) ; l'index unique accepte plusieurs NULL
        builder.Property(e => e.Prenom).HasColumnName("prenom").IsRequired().HasMaxLength(100);
        builder.Property(e => e.Nom).HasColumnName("nom").IsRequired().HasMaxLength(100);
        builder.Property(e => e.DateNaissance).HasColumnName("date_naissance").IsRequired();
        builder.Property(e => e.Sexe).HasColumnName("sexe").HasMaxLength(10);
        builder.Property(e => e.StatutEleveId).HasColumnName("statut_eleve_id").IsRequired();
        builder.Property(e => e.Actif).HasColumnName("actif").IsRequired();
        builder.Property(e => e.LieuNaissance).HasColumnName("lieu_naissance").HasMaxLength(100);
        builder.Property(e => e.EtablissementPrecedent).HasColumnName("etablissement_precedent").HasMaxLength(150);
        builder.Property(e => e.PhotoNomFichier).HasColumnName("photo_nom_fichier").HasMaxLength(260);
        builder.Property(e => e.Adresse).HasColumnName("adresse").HasMaxLength(Eleve.LongueurAdresseMax);
        builder.Property(e => e.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(e => e.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(e => new { e.EtablissementId, e.NumeroMatricule }).IsUnique();
        builder.HasIndex(e => new { e.EtablissementId, e.StatutEleveId });
        builder.HasIndex(e => new { e.EtablissementId, e.Nom, e.Prenom });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(e => e.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StatutEleve>().WithMany().HasForeignKey(e => e.StatutEleveId).OnDelete(DeleteBehavior.Restrict);
    }
}
