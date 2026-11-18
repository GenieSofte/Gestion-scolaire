using GenieSoft.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GenieSoft.Persistence.Commun.Configurations;

public sealed class UtilisateurConfiguration : IEntityTypeConfiguration<Utilisateur>
{
    public void Configure(EntityTypeBuilder<Utilisateur> builder)
    {
        builder.ToTable("utilisateur");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).HasColumnName("utilisateur_id");
        builder.Property(u => u.EtablissementId).HasColumnName("etablissement_id").IsRequired();
        builder.Property(u => u.NomUtilisateur).HasColumnName("nom_utilisateur").IsRequired().HasMaxLength(100);
        builder.Property(u => u.MotDePasseHash).HasColumnName("mot_de_passe_hash").IsRequired();
        builder.Property(u => u.NomComplet).HasColumnName("nom_complet").IsRequired().HasMaxLength(200);
        builder.Property(u => u.Telephone).HasColumnName("telephone").HasMaxLength(30);
        builder.Property(u => u.Email).HasColumnName("email").HasMaxLength(200);
        builder.Property(u => u.Actif).HasColumnName("actif").IsRequired();
        builder.Property(u => u.EstAdministrateurPrincipal).HasColumnName("est_administrateur_principal").IsRequired().HasDefaultValue(false);
        builder.Property(u => u.DerniereConnexion).HasColumnName("derniere_connexion");
        builder.Property(u => u.TentativesEchec).HasColumnName("tentatives_echec").IsRequired();
        builder.Property(u => u.VerrouilleJusquA).HasColumnName("verrouille_jusqu_a");
        builder.Property(u => u.DoitChangerMotDePasse).HasColumnName("doit_changer_mot_de_passe").IsRequired().HasDefaultValue(false);
        builder.Property(u => u.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(u => u.TamponSecurite).HasColumnName("tampon_securite").IsRequired();
        builder.Property(u => u.MotDePasseTemporaireExpireLe).HasColumnName("mot_de_passe_temporaire_expire_le");
        builder.Property(u => u.ReinitialiseParSupportLe).HasColumnName("reinitialise_par_support_le");
        builder.Property(u => u.DateCreation).HasColumnName("date_creation").IsRequired();
        builder.Property(u => u.DateModification).HasColumnName("date_modification");
        builder.ConfigurerColonnesSynchronisation();

        builder.HasIndex(u => new { u.EtablissementId, u.NomUtilisateur }).IsUnique();
        builder.HasIndex(u => new { u.EtablissementId, u.Actif });
        builder.HasOne<Etablissement>().WithMany().HasForeignKey(u => u.EtablissementId).OnDelete(DeleteBehavior.Restrict);
    }
}
