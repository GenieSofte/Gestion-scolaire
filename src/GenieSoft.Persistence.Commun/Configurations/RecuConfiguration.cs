using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class RecuConfiguration : IEntityTypeConfiguration<Recu>
{
    public void Configure(EntityTypeBuilder<Recu> builder)
    {
        builder.ToTable("recu");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("recu_id");
        builder.Property(r => r.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(r => r.NumeroRecu).HasColumnName("numero_recu").IsRequired().HasMaxLength(50);
        builder.Property(r => r.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(r => r.PaiementId).HasColumnName("paiement_id");
        builder.Property(r => r.Montant).HasColumnName("montant").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(r => r.Motif).HasColumnName("motif").HasMaxLength(250);
        builder.Property(r => r.DateEmission).HasColumnName("date_emission").IsRequired();
        builder.Property(r => r.EmisPar).HasColumnName("emis_par");
        builder.Property(r => r.Annule).HasColumnName("annule").IsRequired();
        builder.Property(r => r.MotifAnnulation).HasColumnName("motif_annulation").HasMaxLength(250);
        builder.Property(r => r.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(r => r.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(r => new { r.EtablissementId, r.NumeroRecu }).IsUnique();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(r => r.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(r => r.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(r => r.EmisPar).OnDelete(DeleteBehavior.SetNull);
    }
}
