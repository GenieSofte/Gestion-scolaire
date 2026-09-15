using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Infrastructure.Persistence.Configurations;

public sealed class ChangementServeurConfiguration : IEntityTypeConfiguration<ChangementServeur>
{
    public void Configure(EntityTypeBuilder<ChangementServeur> builder)
    {
        builder.ToTable("changement_serveur");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("changement_serveur_id");
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(c => c.NumeroSequence).HasColumnName("numero_sequence").UseIdentityAlwaysColumn();
        builder.Property(c => c.NomTable).HasColumnName("nom_table").IsRequired().HasMaxLength(100);
        builder.Property(c => c.EnregistrementId).HasColumnName("enregistrement_id").IsRequired();
        builder.Property(c => c.TypeOperation).HasColumnName("type_operation").IsRequired().HasMaxLength(20);
        builder.Property(c => c.IdChangementClient).HasColumnName("id_changement_client").IsRequired();
        builder.Property(c => c.DateApplication).HasColumnName("date_application").IsRequired();

        builder.HasIndex(c => new { c.EtablissementId, c.IdChangementClient }).IsUnique();
        builder.HasIndex(c => new { c.EtablissementId, c.NumeroSequence });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
