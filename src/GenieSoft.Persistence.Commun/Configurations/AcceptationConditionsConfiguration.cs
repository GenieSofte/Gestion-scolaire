using GenieSoft.Domain.Entities;
using GenieSoft.Domain.Regles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class AcceptationConditionsConfiguration : IEntityTypeConfiguration<AcceptationConditions>
{
    public void Configure(EntityTypeBuilder<AcceptationConditions> builder)
    {
        builder.ToTable("acceptation_conditions");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("acceptation_conditions_id");
        builder.Property(a => a.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(a => a.UtilisateurId).HasColumnName("utilisateur_id").IsRequired();
        builder.Property(a => a.Document).HasColumnName("document").HasMaxLength(40).IsRequired();
        builder.Property(a => a.Version).HasColumnName("version").HasMaxLength(DocumentsLegaux.LongueurMaxVersion).IsRequired();
        builder.Property(a => a.AccepteeLe).HasColumnName("acceptee_le").IsRequired();
        builder.Property(a => a.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(a => a.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(a => new { a.UtilisateurId, a.Document, a.Version });

        // Aucune clé étrangère, volontairement : l'acceptation se fait juste après la connexion, parfois sur un poste neuf dont la
        // base locale n'a pas encore reçu la ligne de l'utilisateur ni celle de l'établissement (première synchronisation en cours).
    }
}
