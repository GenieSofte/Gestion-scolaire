using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class DepenseConfiguration : IEntityTypeConfiguration<Depense>
{
    public void Configure(EntityTypeBuilder<Depense> builder)
    {
        builder.ToTable("depense");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("depense_id");
        builder.Property(d => d.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(d => d.CategorieDepenseId).HasColumnName("categorie_depense_id").IsRequired();
        builder.Property(d => d.ModePaiementId).HasColumnName("mode_paiement_id").IsRequired();
        builder.Property(d => d.Montant).HasColumnName("montant").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(d => d.DateDepense).HasColumnName("date_depense").IsRequired();
        builder.Property(d => d.Fournisseur).HasColumnName("fournisseur").IsRequired().HasMaxLength(150);
        builder.Property(d => d.ReferenceFacture).HasColumnName("reference_facture").HasMaxLength(50);
        builder.Property(d => d.CheminJustificatif).HasColumnName("chemin_justificatif").HasMaxLength(500);
        builder.Property(d => d.Description).HasColumnName("description").HasMaxLength(250);
        builder.Property(d => d.EnregistrePar).HasColumnName("enregistre_par");
        builder.Property(d => d.Annulee).HasColumnName("annulee").IsRequired();
        builder.Property(d => d.MotifAnnulation).HasColumnName("motif_annulation").HasMaxLength(250);
        builder.Property(d => d.EnseignantId).HasColumnName("enseignant_id");
        builder.Property(d => d.MoisPaye).HasColumnName("mois_paye");
        builder.Property(d => d.NombreHeures).HasColumnName("nombre_heures").HasColumnType("decimal(6,2)");
        builder.Property(d => d.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(d => d.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        // Travail 12c : année de rattachement (null = donnée d'avant le rattachement).
        builder.Property(d => d.AnneeScolaireId).HasColumnName("annee_scolaire_id");
        builder.HasIndex(d => new { d.EtablissementId, d.AnneeScolaireId });
        builder.HasIndex(d => new { d.EtablissementId, d.DateDepense });
        builder.HasIndex(d => new { d.EtablissementId, d.EnseignantId, d.MoisPaye });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(d => d.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<CategorieDepense>().WithMany().HasForeignKey(d => d.CategorieDepenseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ModePaiement>().WithMany().HasForeignKey(d => d.ModePaiementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(d => d.EnregistrePar).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Enseignant>().WithMany().HasForeignKey(d => d.EnseignantId).OnDelete(DeleteBehavior.Restrict);
    }
}
