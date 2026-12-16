using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

/// <summary>Table <c>carte_scolaire</c> (RAPPORT.md §127.6-D, lot 2) : le registre des cartes émises. L'index sur (élève, année) n'est
/// volontairement PAS unique : deux postes hors ligne peuvent émettre la même carte, et une carte remplacée reste au registre. La règle
/// « une seule carte valable par élève et par année » est revalidée par le serveur au push (PousserChangementsHandler).</summary>
public sealed class CarteScolaireConfiguration : IEntityTypeConfiguration<CarteScolaire>
{
    public void Configure(EntityTypeBuilder<CarteScolaire> builder)
    {
        builder.ToTable("carte_scolaire");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("carte_scolaire_id");
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(c => c.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(c => c.InscriptionId).HasColumnName("inscription_id").IsRequired();
        builder.Property(c => c.AnneeScolaireId).HasColumnName("annee_scolaire_id").IsRequired();
        builder.Property(c => c.Rang).HasColumnName("rang").IsRequired();
        builder.Property(c => c.Numero).HasColumnName("numero").HasMaxLength(CarteScolaire.LongueurNumeroMax).IsRequired();
        builder.Property(c => c.Statut).HasColumnName("statut").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(c => c.EmiseLe).HasColumnName("emise_le").IsRequired();
        builder.Property(c => c.EmiseParId).HasColumnName("emise_par_id");
        builder.Property(c => c.MotifFinValidite).HasColumnName("motif_fin_validite").HasMaxLength(CarteScolaire.LongueurMotifMax);
        builder.Property(c => c.FinValiditeLe).HasColumnName("fin_validite_le");
        builder.Property(c => c.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(c => c.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        // Code court (RAPPORT.md §231) : null pour une carte d'avant ; la page publique cherche une carte par (école, code).
        builder.Property(c => c.Code).HasColumnName("code").HasMaxLength(CarteScolaire.LongueurCode);

        builder.HasIndex(c => new { c.EleveId, c.AnneeScolaireId });
        builder.HasIndex(c => new { c.EtablissementId, c.Code });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(c => c.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Inscription>().WithMany().HasForeignKey(c => c.InscriptionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AnneeScolaire>().WithMany().HasForeignKey(c => c.AnneeScolaireId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(c => c.EmiseParId).OnDelete(DeleteBehavior.Restrict);
    }
}
