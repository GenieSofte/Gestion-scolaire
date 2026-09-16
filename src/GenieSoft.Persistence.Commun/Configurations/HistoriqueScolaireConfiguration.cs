using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class HistoriqueScolaireConfiguration : IEntityTypeConfiguration<HistoriqueScolaire>
{
    public void Configure(EntityTypeBuilder<HistoriqueScolaire> builder)
    {
        builder.ToTable("historique_scolaire");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).HasColumnName("historique_id");
        builder.Property(h => h.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(h => h.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(h => h.AnneeScolaire).HasColumnName("annee_scolaire").IsRequired().HasMaxLength(20);
        builder.Property(h => h.NomEtablissement).HasColumnName("nom_etablissement").IsRequired().HasMaxLength(200);
        builder.Property(h => h.NiveauClasse).HasColumnName("niveau_classe").IsRequired().HasMaxLength(50);
        builder.Property(h => h.MoyenneGenerale).HasColumnName("moyenne_generale").HasColumnType("decimal(5,2)");
        builder.Property(h => h.Rang).HasColumnName("rang");
        builder.Property(h => h.Decision).HasColumnName("decision").HasMaxLength(200);
        builder.Property(h => h.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Ignore(h => h.DateModification);
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(h => h.EleveId);
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(h => h.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(h => h.EleveId).OnDelete(DeleteBehavior.Restrict);
    }
}
