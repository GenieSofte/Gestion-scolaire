using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class PaiementConfiguration : IEntityTypeConfiguration<Paiement>
{
    public void Configure(EntityTypeBuilder<Paiement> builder)
    {
        builder.ToTable("paiement");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("paiement_id");
        builder.Property(p => p.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(p => p.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(p => p.EcheancierId).HasColumnName("echeancier_id").IsRequired();
        builder.Property(p => p.Montant).HasColumnName("montant").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(p => p.DatePaiement).HasColumnName("date_paiement").IsRequired();
        builder.Property(p => p.ModePaiementId).HasColumnName("mode_paiement_id").IsRequired();
        builder.Property(p => p.ReferenceTransaction).HasColumnName("reference_transaction").HasMaxLength(100);
        builder.Property(p => p.RecuId).HasColumnName("recu_id");
        builder.Property(p => p.EnregistrePar).HasColumnName("enregistre_par");
        builder.Property(p => p.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(p => p.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(p => new { p.EtablissementId, p.EleveId, p.DatePaiement });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(p => p.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(p => p.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Echeancier>().WithMany().HasForeignKey(p => p.EcheancierId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ModePaiement>().WithMany().HasForeignKey(p => p.ModePaiementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Recu>().WithMany().HasForeignKey(p => p.RecuId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(p => p.EnregistrePar).OnDelete(DeleteBehavior.SetNull);
    }
}
