using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class EnseignantConfiguration : IEntityTypeConfiguration<Enseignant>
{
    public void Configure(EntityTypeBuilder<Enseignant> builder)
    {
        builder.ToTable("enseignant");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("enseignant_id");
        builder.Property(e => e.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(e => e.CodeEnseignant).HasColumnName("code_enseignant").HasMaxLength(50);
        builder.Property(e => e.Prenom).HasColumnName("prenom").IsRequired().HasMaxLength(100);
        builder.Property(e => e.Nom).HasColumnName("nom").IsRequired().HasMaxLength(100);
        builder.Property(e => e.Sexe).HasColumnName("sexe").HasMaxLength(10);
        builder.Property(e => e.Telephone).HasColumnName("telephone").HasMaxLength(30);
        builder.Property(e => e.Qualification).HasColumnName("qualification").HasMaxLength(100);
        builder.Property(e => e.StatutEnseignantId).HasColumnName("statut_enseignant_id").IsRequired();
        builder.Property(e => e.Specialite).HasColumnName("specialite").HasMaxLength(100);
        builder.Property(e => e.Email).HasColumnName("email").HasMaxLength(150);
        builder.Property(e => e.NumeroCarteIdentite).HasColumnName("numero_carte_identite").HasMaxLength(50);
        builder.Property(e => e.AnneesExperience).HasColumnName("annees_experience");
        builder.Property(e => e.Actif).HasColumnName("actif").IsRequired();
        builder.Property(e => e.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(e => e.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(e => new { e.EtablissementId, e.Actif });

        // Compte de connexion (RAPPORT.md §143) : un compte ne peut être lié qu'à un seul enseignant.
        builder.Property(e => e.UtilisateurId).HasColumnName("utilisateur_id");
        builder.HasIndex(e => e.UtilisateurId).IsUnique().HasFilter("utilisateur_id IS NOT NULL");
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(e => e.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StatutEnseignant>().WithMany().HasForeignKey(e => e.StatutEnseignantId).OnDelete(DeleteBehavior.Restrict);
    }
}
