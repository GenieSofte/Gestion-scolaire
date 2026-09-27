using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class CandidatExamenConfiguration : IEntityTypeConfiguration<CandidatExamen>
{
    public void Configure(EntityTypeBuilder<CandidatExamen> builder)
    {
        builder.ToTable("candidat_examen");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("candidat_examen_id");
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(c => c.SessionExamenId).HasColumnName("session_examen_id").IsRequired();
        builder.Property(c => c.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(c => c.ClasseId).HasColumnName("classe_id").IsRequired();
        builder.Property(c => c.Resultat).HasColumnName("resultat").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(c => c.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(c => c.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(c => c.SessionExamenId);
        builder.HasIndex(c => new { c.SessionExamenId, c.EleveId }).IsUnique();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SessionExamen>().WithMany().HasForeignKey(c => c.SessionExamenId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(c => c.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(c => c.ClasseId).OnDelete(DeleteBehavior.Restrict);
    }
}
