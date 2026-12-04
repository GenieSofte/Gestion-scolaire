using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

/// <summary>Table <c>remboursement</c> (Finances, Travail 1b) : argent rendu sur le crédit d'un élève.</summary>
public sealed class RemboursementConfiguration : IEntityTypeConfiguration<Remboursement>
{
    public void Configure(EntityTypeBuilder<Remboursement> builder)
    {
        builder.ToTable("remboursement");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("remboursement_id");
        builder.Property(r => r.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(r => r.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(r => r.Montant).HasColumnName("montant").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(r => r.Motif).HasColumnName("motif").HasMaxLength(250).IsRequired();
        builder.Property(r => r.DateRemboursement).HasColumnName("date_remboursement").IsRequired();
        builder.Property(r => r.ModePaiementId).HasColumnName("mode_paiement_id").IsRequired();
        builder.Property(r => r.NumeroPiece).HasColumnName("numero_piece").HasMaxLength(50).IsRequired();
        builder.Property(r => r.EffectuePar).HasColumnName("effectue_par");
        builder.Property(r => r.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(r => r.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        // Travail 12c : année de rattachement (null = donnée d'avant le rattachement).
        builder.Property(r => r.AnneeScolaireId).HasColumnName("annee_scolaire_id");
        builder.HasIndex(r => new { r.EtablissementId, r.AnneeScolaireId });
        builder.HasIndex(r => new { r.EtablissementId, r.EleveId });
        builder.HasIndex(r => new { r.EtablissementId, r.NumeroPiece }).IsUnique();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(r => r.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(r => r.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ModePaiement>().WithMany().HasForeignKey(r => r.ModePaiementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(r => r.EffectuePar).OnDelete(DeleteBehavior.SetNull);
    }
}
