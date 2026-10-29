using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

/// <summary>Propre au serveur (Infrastructure, pas Persistence.Commun) : le serveur seul attribue les numéros de matricule (RAPPORT.md §139).</summary>
public sealed class PlageMatriculeConfiguration : IEntityTypeConfiguration<PlageMatricule>
{
    public void Configure(EntityTypeBuilder<PlageMatricule> builder)
    {
        builder.ToTable("plage_matricule");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("plage_matricule_id");
        builder.Property(p => p.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(p => p.AppareilId).HasColumnName("appareil_id").IsRequired();
        builder.Property(p => p.Cle).HasColumnName("cle").IsRequired().HasMaxLength(10);
        builder.Property(p => p.Debut).HasColumnName("debut").IsRequired();
        builder.Property(p => p.Fin).HasColumnName("fin").IsRequired();
        builder.Property(p => p.AttribueeLe).HasColumnName("attribuee_le").IsRequired();
        builder.Property(p => p.DemandeId).HasColumnName("demande_id").IsRequired();

        // Deux demandes simultanées calculeraient le même début : l'une des deux échoue ici au lieu de produire des doublons.
        builder.HasIndex(p => new { p.EtablissementId, p.Cle, p.Debut }).IsUnique();
        // Idempotence : une demande ne reçoit jamais deux plages, même si deux renvois arrivent en même temps.
        builder.HasIndex(p => new { p.EtablissementId, p.DemandeId }).IsUnique();
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(p => p.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
