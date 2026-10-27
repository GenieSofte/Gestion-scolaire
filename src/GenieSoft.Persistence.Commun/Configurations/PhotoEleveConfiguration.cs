using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

/// <summary>Table <c>photo_eleve</c> (RAPPORT.md §127.6, lot 5) : la photo d'identité de l'élève, en JPEG, dans la base (chiffrée par SQLCipher sur le
/// poste), jamais dans un fichier en clair. L'index sur (établissement, élève) n'est volontairement PAS unique : deux postes hors ligne peuvent prendre
/// une photo du même élève ; la règle « une seule photo active par élève » est revalidée par le serveur au push.</summary>
public sealed class PhotoEleveConfiguration : IEntityTypeConfiguration<PhotoEleve>
{
    public void Configure(EntityTypeBuilder<PhotoEleve> builder)
    {
        builder.ToTable("photo_eleve");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("photo_eleve_id");
        builder.Property(p => p.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(p => p.EleveId).HasColumnName("eleve_id").IsRequired();
        builder.Property(p => p.Contenu).HasColumnName("contenu").IsRequired();
        builder.Property(p => p.Largeur).HasColumnName("largeur").IsRequired();
        builder.Property(p => p.Hauteur).HasColumnName("hauteur").IsRequired();
        builder.Property(p => p.Empreinte).HasColumnName("empreinte").HasMaxLength(64).IsRequired();
        builder.Property(p => p.DeposeLe).HasColumnName("depose_le").IsRequired();
        builder.Property(p => p.DeposeParId).HasColumnName("depose_par_id");
        builder.Property(p => p.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(p => p.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(p => new { p.EtablissementId, p.EleveId });

        builder.HasOne<Etablissement>().WithMany().HasForeignKey(p => p.EtablissementId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Eleve>().WithMany().HasForeignKey(p => p.EleveId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Utilisateur>().WithMany().HasForeignKey(p => p.DeposeParId).OnDelete(DeleteBehavior.Restrict);
    }
}
