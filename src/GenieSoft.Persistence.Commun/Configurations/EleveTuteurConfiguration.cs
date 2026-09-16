using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class EleveTuteurConfiguration : IEntityTypeConfiguration<EleveTuteur>
{
    public void Configure(EntityTypeBuilder<EleveTuteur> builder)
    {
        builder.ToTable("eleve_tuteur");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("eleve_tuteur_id");
        builder.Property(e => e.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(e => e.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(e => e.TuteurId).HasColumnName("tuteur_id").IsRequired();
        builder.Property(e => e.ContactUrgence).HasColumnName("contact_urgence").IsRequired();
        builder.Property(e => e.OrdrePriorite).HasColumnName("ordre_priorite");
        builder.Property(e => e.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(e => e.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(e => new { e.EleveId, e.TuteurId }).IsUnique();
        builder.HasIndex(e => e.EtablissementId);
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(e => e.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(e => e.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Tuteur>().WithMany().HasForeignKey(e => e.TuteurId).OnDelete(DeleteBehavior.Restrict);
    }
}
