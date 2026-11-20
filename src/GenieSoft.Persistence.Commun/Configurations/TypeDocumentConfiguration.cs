using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class TypeDocumentConfiguration : IEntityTypeConfiguration<TypeDocument>
{
    public void Configure(EntityTypeBuilder<TypeDocument> builder)
    {
        builder.ToTable("type_document");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("type_document_id");
        builder.Property(t => t.Nom).HasColumnName("nom").IsRequired().HasMaxLength(100);
        builder.Property(t => t.Obligatoire).HasColumnName("obligatoire").IsRequired();
        builder.Property(t => t.Systeme).HasColumnName("systeme").IsRequired();
        builder.Property(t => t.EtablissementId).HasColumnName("etablissement_id");
        builder.Property(t => t.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(t => t.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(t => t.EtablissementId).OnDelete(DeleteBehavior.Restrict);

        // Pièce fournie d'office à toutes les écoles (RAPPORT.md §159), posée par migration sur le serveur et sur le poste.
        builder.HasData(new
        {
            Id = TypeDocument.IdCertificatNationalite,
            Nom = TypeDocument.NomCertificatNationalite,
            Obligatoire = true,
            Systeme = true,
            EtablissementId = (Guid?)null,
            DateCreation = new DateTime(2026, 11, 20, 0, 0, 0, DateTimeKind.Utc),
            DateModification = (DateTime?)null,
            EstSupprime = false,
            SupprimeLe = (DateTime?)null,
            SupprimeParId = (Guid?)null,
            HorodatagesChamps = "{}",
        });
    }
}
