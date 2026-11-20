using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class DocumentEleveConfiguration : IEntityTypeConfiguration<DocumentEleve>
{
    public void Configure(EntityTypeBuilder<DocumentEleve> builder)
    {
        builder.ToTable("document_eleve");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("document_id");
        builder.Property(d => d.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(d => d.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(d => d.TypeDocumentId).HasColumnName("type_document_id").IsRequired();
        builder.Property(d => d.CheminFichier).HasColumnName("chemin_fichier").HasMaxLength(500);
        builder.Property(d => d.Fourni).HasColumnName("fourni").IsRequired();
        builder.Property(d => d.DateFourniture).HasColumnName("date_fourniture");
        builder.Property(d => d.FourniPar).HasColumnName("fourni_par").HasMaxLength(150);
        builder.Property(d => d.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(d => d.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(d => new { d.EtablissementId, d.EleveId });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(d => d.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(d => d.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TypeDocument>().WithMany().HasForeignKey(d => d.TypeDocumentId).OnDelete(DeleteBehavior.Restrict);
    }
}
