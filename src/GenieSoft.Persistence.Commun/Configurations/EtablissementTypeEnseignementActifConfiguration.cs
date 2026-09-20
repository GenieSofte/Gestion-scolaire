using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class EtablissementTypeEnseignementActifConfiguration : IEntityTypeConfiguration<EtablissementTypeEnseignementActif>
{
    public void Configure(EntityTypeBuilder<EtablissementTypeEnseignementActif> builder)
    {
        builder.ToTable("etablissement_type_enseignement_actif");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("etablissement_type_enseignement_actif_id");
        builder.Property(e => e.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(e => e.TypeEnseignement).HasColumnName("type_enseignement").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(e => e.DateActivation).HasColumnName("date_activation");
        builder.Property(e => e.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(e => e.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(e => new { e.EtablissementId, e.TypeEnseignement }).IsUnique();
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(e => e.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
