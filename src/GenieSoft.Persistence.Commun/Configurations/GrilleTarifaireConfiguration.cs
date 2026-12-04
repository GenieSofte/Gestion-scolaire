using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class GrilleTarifaireConfiguration : IEntityTypeConfiguration<GrilleTarifaire>
{
    public void Configure(EntityTypeBuilder<GrilleTarifaire> builder)
    {
        builder.ToTable("grille_tarifaire");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).HasColumnName("grille_tarifaire_id");
        builder.Property(g => g.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(g => g.TypeFraisId).HasColumnName("type_frais_id").IsRequired();
        builder.Property(g => g.PeriodeFraisId).HasColumnName("periode_frais_id").IsRequired();
        builder.Property(g => g.Secteur).HasColumnName("secteur").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(g => g.TypeEnseignement).HasColumnName("type_enseignement").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(g => g.NiveauClasseId).HasColumnName("niveau_classe_id");
        builder.Property(g => g.Montant).HasColumnName("montant").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(g => g.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(g => g.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        // Filtrée sur est_supprime=false : sans ce filtre, archiver une grille puis en
        // recréer une avec la même combinaison violerait l'index unique alors que
        // ObtenirParCombinaisonAsync (filtré lui aussi) ne la verrait plus comme un doublon.
        // NiveauClasseId inclus depuis RAPPORT.md §74 : Postgres/SQLite traitent deux NULL
        // comme non-égaux dans un index unique, donc cet index seul ne bloque pas deux
        // grilles "génériques" (niveau=null) pour la même combinaison — c'est
        // ObtenirParCombinaisonAsync (vérifié avant chaque création, voir
        // CreerGrilleTarifaireHandler/ServiceGrillesTarifairesLocal) qui reste le garde-fou
        // réel pour ce cas précis, l'index couvrant les doublons sur un niveau déjà posé.
        // Travail 12c : année de rattachement (null = donnée d'avant le rattachement).
        builder.Property(g => g.AnneeScolaireId).HasColumnName("annee_scolaire_id");
        builder.HasIndex(g => new { g.EtablissementId, g.AnneeScolaireId });
        builder.HasIndex(g => new { g.EtablissementId, g.TypeFraisId, g.PeriodeFraisId, g.Secteur, g.TypeEnseignement, g.NiveauClasseId })
            .IsUnique()
            .HasFilter("est_supprime = false");

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(g => g.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TypeFrais>().WithMany().HasForeignKey(g => g.TypeFraisId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<PeriodeFrais>().WithMany().HasForeignKey(g => g.PeriodeFraisId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<NiveauClasse>().WithMany().HasForeignKey(g => g.NiveauClasseId).OnDelete(DeleteBehavior.Restrict);
    }
}
