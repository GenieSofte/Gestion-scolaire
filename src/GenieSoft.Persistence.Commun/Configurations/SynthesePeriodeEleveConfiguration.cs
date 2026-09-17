using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class SynthesePeriodeEleveConfiguration : IEntityTypeConfiguration<SynthesePeriodeEleve>
{
    public void Configure(EntityTypeBuilder<SynthesePeriodeEleve> builder)
    {
        builder.ToTable("synthese_periode_eleve");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("synthese_id");
        builder.Property(s => s.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(s => s.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(s => s.PeriodeId).HasColumnName("periode_id").IsRequired();
        builder.Property(s => s.ClasseId).HasColumnName("classe_id").IsRequired();
        builder.Property(s => s.MoyennesMatieres).HasColumnName("moyennes_matieres").HasColumnType("jsonb");
        builder.Property(s => s.MoyenneGenerale).HasColumnName("moyenne_generale").HasColumnType("decimal(5,2)");
        builder.Property(s => s.Rang).HasColumnName("rang");
        builder.Property(s => s.EffectifClasse).HasColumnName("effectif_classe");
        builder.Property(s => s.Validee).HasColumnName("validee").IsRequired();
        builder.Property(s => s.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(s => s.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(s => new { s.EtablissementId, s.ClasseId, s.PeriodeId });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(s => s.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(s => s.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PeriodeNotation>().WithMany().HasForeignKey(s => s.PeriodeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Classe>().WithMany().HasForeignKey(s => s.ClasseId).OnDelete(DeleteBehavior.Restrict);
    }
}
