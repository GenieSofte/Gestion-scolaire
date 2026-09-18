using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class SyntheseFinanciereEleveConfiguration : IEntityTypeConfiguration<SyntheseFinanciereEleve>
{
    public void Configure(EntityTypeBuilder<SyntheseFinanciereEleve> builder)
    {
        builder.ToTable("synthese_financiere_eleve");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("synthese_financiere_id");
        builder.Property(s => s.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(s => s.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(s => s.TotalDu).HasColumnName("total_du").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(s => s.TotalPaye).HasColumnName("total_paye").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(s => s.SoldeRestant).HasColumnName("solde_restant").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(s => s.StatutPaiement).HasColumnName("statut_paiement").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(s => s.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(s => s.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(s => new { s.EtablissementId, s.EleveId }).IsUnique();
        builder.HasIndex(s => new { s.EtablissementId, s.StatutPaiement });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(s => s.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(s => s.EleveId).OnDelete(DeleteBehavior.Restrict);
    }
}
