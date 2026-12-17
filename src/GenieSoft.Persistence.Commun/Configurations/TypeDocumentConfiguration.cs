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

        // Aucune pièce d'office : chaque école enregistre les siennes. L'ancien certificat de nationalité (§159) est archivé par la
        // migration RetraitPieceParDefaut, pas effacé : des dossiers d'élèves peuvent y renvoyer.
    }
}
