using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class RemunerationEnseignantConfiguration : IEntityTypeConfiguration<RemunerationEnseignant>
{
    public void Configure(EntityTypeBuilder<RemunerationEnseignant> builder)
    {
        builder.ToTable("remuneration_enseignant");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("remuneration_enseignant_id").ValueGeneratedNever();
        builder.Property(r => r.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(r => r.EnseignantId).HasColumnName("enseignant_id").IsRequired();
        builder.Property(r => r.Mode).HasColumnName("mode").IsRequired();
        builder.Property(r => r.Montant).HasColumnName("montant").HasColumnType("decimal(12,2)").IsRequired();
        builder.Property(r => r.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(r => r.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        // Travail 12c : année de rattachement (null = donnée d'avant le rattachement).
        builder.Property(r => r.AnneeScolaireId).HasColumnName("annee_scolaire_id");
        builder.HasIndex(r => new { r.EtablissementId, r.AnneeScolaireId });
        builder.HasIndex(r => r.EnseignantId).IsUnique();

        // La clé vers l'enseignant suffit au contrôle « lien vers une autre école » du push (ControleReferencesEtablissementEf).
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(r => r.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Enseignant>().WithMany().HasForeignKey(r => r.EnseignantId).OnDelete(DeleteBehavior.Restrict);
    }
}
