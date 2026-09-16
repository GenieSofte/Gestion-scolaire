using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class HistoriqueStatutEleveConfiguration : IEntityTypeConfiguration<HistoriqueStatutEleve>
{
    public void Configure(EntityTypeBuilder<HistoriqueStatutEleve> builder)
    {
        builder.ToTable("historique_statut_eleve");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).HasColumnName("historique_statut_id");
        builder.Property(h => h.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(h => h.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(h => h.AncienStatut).HasColumnName("ancien_statut").IsRequired().HasMaxLength(50);
        builder.Property(h => h.NouveauStatut).HasColumnName("nouveau_statut").IsRequired().HasMaxLength(50);
        builder.Property(h => h.ChangePar).HasColumnName("change_par");
        builder.Property(h => h.DateCreation).HasColumnName("date_changement").IsRequired();
        builder.Ignore(h => h.DateModification);
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(h => new { h.EleveId, h.DateCreation });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(h => h.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(h => h.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(h => h.ChangePar).OnDelete(DeleteBehavior.SetNull);
    }
}
