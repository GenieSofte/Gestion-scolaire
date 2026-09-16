using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class SanctionConfiguration : IEntityTypeConfiguration<Sanction>
{
    public void Configure(EntityTypeBuilder<Sanction> builder)
    {
        builder.ToTable("sanction");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("sanction_id");
        builder.Property(s => s.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(s => s.IncidentId).HasColumnName("incident_id").IsRequired();
        builder.Property(s => s.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(s => s.TypeSanctionId).HasColumnName("type_sanction_id").IsRequired();
        builder.Property(s => s.DateDebut).HasColumnName("date_debut");
        builder.Property(s => s.DateFin).HasColumnName("date_fin");
        builder.Property(s => s.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(s => s.MotifAnnulation).HasColumnName("motif_annulation").HasMaxLength(500);
        builder.Property(s => s.DecidePar).HasColumnName("decide_par");
        builder.Property(s => s.ValidePar).HasColumnName("valide_par");
        builder.Property(s => s.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(s => s.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(s => new { s.EtablissementId, s.EleveId });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(s => s.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<IncidentDisciplinaire>().WithMany().HasForeignKey(s => s.IncidentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(s => s.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TypeSanction>().WithMany().HasForeignKey(s => s.TypeSanctionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(s => s.DecidePar).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(s => s.ValidePar).OnDelete(DeleteBehavior.SetNull);
    }
}
