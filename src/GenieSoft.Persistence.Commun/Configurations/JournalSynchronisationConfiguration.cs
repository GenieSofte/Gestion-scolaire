using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class JournalSynchronisationConfiguration : IEntityTypeConfiguration<JournalSynchronisation>
{
    public void Configure(EntityTypeBuilder<JournalSynchronisation> builder)
    {
        builder.ToTable("journal_synchronisation");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).HasColumnName("sync_log_id");
        builder.Property(j => j.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(j => j.AppareilId).HasColumnName("appareil_id").IsRequired();
        builder.Property(j => j.DebutSync).HasColumnName("debut_sync").IsRequired();
        builder.Property(j => j.FinSync).HasColumnName("fin_sync");
        builder.Property(j => j.EnregistrementsPousses).HasColumnName("enregistrements_pousses");
        builder.Property(j => j.EnregistrementsTires).HasColumnName("enregistrements_tires");
        builder.Property(j => j.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Ignore(j => j.DateCreation);
        builder.Property(j => j.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(j => new { j.EtablissementId, j.AppareilId });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(j => j.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Appareil>().WithMany().HasForeignKey(j => j.AppareilId).OnDelete(DeleteBehavior.Restrict);
    }
}
