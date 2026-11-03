using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class CategorieDepenseConfiguration : IEntityTypeConfiguration<CategorieDepense>
{
    public void Configure(EntityTypeBuilder<CategorieDepense> builder)
    {
        builder.ToTable("categorie_depense");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("categorie_depense_id");
        builder.Property(c => c.Nom).HasColumnName("nom").IsRequired().HasMaxLength(150);
        builder.Property(c => c.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(c => c.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(c => c.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(c => c.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(c => c.EtablissementId).OnDelete(DeleteBehavior.Restrict);

        // Salaires des enseignants (spec 2026-11-03) : seule catégorie fournie d'office, posée par migration sur le serveur et sur le poste.
        builder.HasData(new
        {
            Id = CategorieDepense.IdSalairesEnseignants,
            Nom = CategorieDepense.NomSalairesEnseignants,
            Systeme = true,
            EtablissementId = (Guid?)null,
            DateCreation = new DateTime(2026, 11, 3, 0, 0, 0, DateTimeKind.Utc),
            DateModification = (DateTime?)null,
            EstSupprime = false,
            SupprimeLe = (DateTime?)null,
            SupprimeParId = (Guid?)null,
            HorodatagesChamps = "{}",
        });
    }
}
