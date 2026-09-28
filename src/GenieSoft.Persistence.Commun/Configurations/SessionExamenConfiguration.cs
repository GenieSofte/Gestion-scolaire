using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class SessionExamenConfiguration : IEntityTypeConfiguration<SessionExamen>
{
    public void Configure(EntityTypeBuilder<SessionExamen> builder)
    {
        builder.ToTable("session_examen");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("session_examen_id");
        builder.Property(s => s.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(s => s.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(s => s.AnneeScolaireId).HasColumnName("annee_scolaire_id").IsRequired();
        builder.Property(s => s.Etape).HasColumnName("etape").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(s => s.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(s => s.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(s => new { s.EtablissementId, s.Type, s.AnneeScolaireId });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(s => s.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AnneeScolaire>().WithMany().HasForeignKey(s => s.AnneeScolaireId).OnDelete(DeleteBehavior.Restrict);
    }
}
