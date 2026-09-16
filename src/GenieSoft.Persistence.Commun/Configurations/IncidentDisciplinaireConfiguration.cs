using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class IncidentDisciplinaireConfiguration : IEntityTypeConfiguration<IncidentDisciplinaire>
{
    public void Configure(EntityTypeBuilder<IncidentDisciplinaire> builder)
    {
        builder.ToTable("incident_disciplinaire");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).HasColumnName("incident_id");
        builder.Property(i => i.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(i => i.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(i => i.ClasseId).HasColumnName("classe_id");
        builder.Property(i => i.Date).HasColumnName("date").IsRequired();
        builder.Property(i => i.Lieu).HasColumnName("lieu").HasMaxLength(200);
        builder.Property(i => i.TypeIncidentId).HasColumnName("type_incident_id").IsRequired();
        builder.Property(i => i.Gravite).HasColumnName("gravite").HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.Description).HasColumnName("description");
        builder.Property(i => i.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(i => i.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(i => i.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(i => new { i.EtablissementId, i.EleveId });
        builder.HasIndex(i => new { i.EtablissementId, i.Statut });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(i => i.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(i => i.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(i => i.ClasseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TypeIncident>().WithMany().HasForeignKey(i => i.TypeIncidentId).OnDelete(DeleteBehavior.Restrict);
    }
}
