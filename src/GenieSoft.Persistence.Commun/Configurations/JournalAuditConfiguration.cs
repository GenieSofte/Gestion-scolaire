using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class JournalAuditConfiguration : IEntityTypeConfiguration<JournalAudit>
{
    public void Configure(EntityTypeBuilder<JournalAudit> builder)
    {
        builder.ToTable("journal_audit");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).HasColumnName("journal_id");
        builder.Property(j => j.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(j => j.UtilisateurId).HasColumnName("utilisateur_id").IsRequired();
        builder.Property(j => j.Action).HasColumnName("action").IsRequired().HasMaxLength(100);
        builder.Property(j => j.Module).HasColumnName("module").HasMaxLength(50);
        builder.Property(j => j.TypeEntite).HasColumnName("type_entite").HasMaxLength(50);
        builder.Property(j => j.EntiteId).HasColumnName("entite_id");
        builder.Property(j => j.AnciennesValeurs).HasColumnName("anciennes_valeurs").HasColumnType("jsonb");
        builder.Property(j => j.NouvellesValeurs).HasColumnName("nouvelles_valeurs").HasColumnType("jsonb");
        builder.Property(j => j.Horodatage).HasColumnName("horodatage").IsRequired();
        builder.Property(j => j.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Ignore(j => j.DateModification);
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(j => new { j.EtablissementId, j.Horodatage });
        builder.HasIndex(j => new { j.EtablissementId, j.TypeEntite, j.EntiteId });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(j => j.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(j => j.UtilisateurId).OnDelete(DeleteBehavior.Restrict);
    }
}
