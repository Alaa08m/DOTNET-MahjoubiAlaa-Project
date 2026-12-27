using System.Data;
using MahjoubiAlaa_MVC.Data;
using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MahjoubiAlaa_MVC.Services;

public class UtilisateurService(ApplicationDbContext db, UserManager<ApplicationUser> users)
{
    private static IdentityResult Refus(string message) =>
        IdentityResult.Failed(new IdentityError { Code = "Cabinet", Description = message });

    public static string Message(IdentityResult resultat) =>
        string.Join(" ", resultat.Errors.Select(e => e.Code switch
        {
            "Cabinet" => e.Description,
            "DuplicateEmail" or "DuplicateUserName" => "Cette adresse e-mail est déjà utilisée.",
            "InvalidEmail" or "InvalidUserName" => "Adresse e-mail invalide.",
            "ConcurrencyFailure" => "Ce compte a changé. Actualisez la page.",
            _ when e.Code.StartsWith("Password") =>
                "Utilisez au moins 8 caractères, une majuscule, une minuscule, un chiffre et un caractère spécial.",
            _ => "Opération impossible. Vérifiez les informations saisies."
        }).Distinct());

    public async Task<ListeUtilisateurs> ListerAsync(string moi, string? recherche, string? role,
        string? etat, int numero)
    {
        const int taille = 12;
        var query = db.Users.AsNoTracking();
        recherche = recherche?.Trim();
        foreach (var mot in ListesHorizon.Mots(recherche))
            query = query.Where(u => EF.Functions.Collate(u.NomComplet + " " + (u.Email ?? ""),
                ListesHorizon.Collation).Contains(mot));
        var affectations = from lien in db.UserRoles
                           join r in db.Roles on lien.RoleId equals r.Id
                           select new { lien.UserId, r.Name };

        if (RolesCabinet.Connu(role))
            query = query.Where(u => affectations.Any(a => a.UserId == u.Id && a.Name == role));
        if (etat == "actif") query = query.Where(u => u.Actif);
        if (etat == "inactif") query = query.Where(u => !u.Actif);

        int total = await query.CountAsync();
        int pages = Math.Max(1, (int)Math.Ceiling(total / (double)taille));
        numero = Math.Clamp(numero, 1, pages);
        var comptes = await query.OrderBy(u => u.NomComplet).ThenBy(u => u.Id)
            .Skip((numero - 1) * taille).Take(taille)
            .Select(u => new { u.Id, u.NomComplet, u.Email, u.Actif, u.LockoutEnabled,
                u.LockoutEnd, u.ConcurrencyStamp }).ToListAsync();

        if (comptes.Count == 0)
            return new ListeUtilisateurs([], recherche, role, etat, numero, pages, total);
        var ids = comptes.Select(u => u.Id).ToList();
        var roles = await affectations.Where(a => ids.Contains(a.UserId)).ToListAsync();
        var lignes = comptes.Select(u => new LigneUtilisateur(u.Id, u.NomComplet, u.Email ?? "",
            string.Join(", ", roles.Where(a => a.UserId == u.Id)
                .Select(a => RolesCabinet.Libelle(a.Name ?? "")).DefaultIfEmpty("Sans rôle")),
            u.Actif, u.LockoutEnabled && u.LockoutEnd > DateTimeOffset.UtcNow, u.Id == moi,
            u.ConcurrencyStamp)).ToList();
        return new ListeUtilisateurs(lignes, recherche, role, etat, numero, pages, total);
    }

    // Les opérations sensibles se font dans une transaction. La ligne du rôle administrateur
    // sert de verrou commun pour éviter deux retraits simultanés du dernier accès.
    private async Task<bool> AdministrateurActifAsync(string acteur)
    {
        await db.Database.ExecuteSqlRawAsync(
            "SELECT [Id] FROM [AspNetRoles] WITH (UPDLOCK, HOLDLOCK) WHERE [NormalizedName] = N'ADMINISTRATEUR'");
        return await AdministrateursActifs().AnyAsync(u => u.Id == acteur);
    }

    private IQueryable<ApplicationUser> AdministrateursActifs() =>
        from u in db.Users.AsNoTracking()
        join lien in db.UserRoles on u.Id equals lien.UserId
        join role in db.Roles on lien.RoleId equals role.Id
        where u.Actif && role.Name == RolesCabinet.Admin
        select u;

    private async Task<IdentityResult> AutoriserRetraitAsync(string acteur, string cible)
    {
        if (acteur == cible) return Refus("Vous devez conserver votre propre accès administrateur.");
        if (!await AdministrateursActifs().AnyAsync(u => u.Id != cible))
            return Refus("Le cabinet doit conserver au moins un administrateur actif.");
        return IdentityResult.Success;
    }

    private async Task<bool> FicheUtiliseeAsync(int id) =>
        await db.Patients.AnyAsync(p => p.PsychiatreId == id) ||
        await db.RendezVous.AnyAsync(r => r.PsychiatreId == id);

    private static bool VersionValide(ApplicationUser compte, string? version) =>
        !string.IsNullOrEmpty(version) && version == compte.ConcurrencyStamp;

    public async Task<IdentityResult> EnregistrerAsync(string acteur, UtilisateurFormViewModel model)
    {
        if (!RolesCabinet.Connu(model.Role)) return Refus("Rôle non reconnu.");
        bool creation = model.Id == null;
        if (creation && (string.IsNullOrWhiteSpace(model.MotDePasse) || model.Confirmation != model.MotDePasse))
            return Refus("Saisissez et confirmez le mot de passe.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await AdministrateurActifAsync(acteur)) return Refus("Accès administrateur requis.");
        var compte = creation ? new ApplicationUser { Actif = true, EmailConfirmed = true }
            : await users.FindByIdAsync(model.Id!);
        if (compte == null || (!creation && !VersionValide(compte, model.Version)))
            return Refus("Compte absent ou modifié. Rouvrez la fiche depuis la liste.");

        var anciens = creation ? new List<string>() : (await users.GetRolesAsync(compte)).ToList();
        if (!creation && model.Role != RolesCabinet.Admin && (compte.Id == acteur || anciens.Contains(RolesCabinet.Admin)))
        {
            var autorisation = await AutoriserRetraitAsync(acteur, compte.Id);
            if (!autorisation.Succeeded) return autorisation;
        }

        var fiche = creation ? null : await db.Psychiatres.SingleOrDefaultAsync(p => p.UserId == compte.Id);
        var email = model.Email.Trim();
        if (email.Length > 256) return Refus("Adresse e-mail trop longue.");
        var autre = await users.FindByEmailAsync(email);
        if (autre != null && autre.Id != compte.Id) return Refus("Cette adresse e-mail est déjà utilisée.");

        if (model.Role == RolesCabinet.Psy)
        {
            if (string.IsNullOrWhiteSpace(model.Nom) || string.IsNullOrWhiteSpace(model.Prenom))
                return Refus("Renseignez le nom et le prénom du psychiatre.");
            if (!model.SpecialiteId.HasValue || !await db.Specialites.AnyAsync(s => s.SpecialiteId == model.SpecialiteId.Value))
                return Refus("Choisissez une spécialité existante.");
            if (!FactureService.LireMontant(model.Tarif, out var tarif) || tarif > 10000m)
                return Refus("Le tarif doit être compris entre 0 et 10 000 DH, avec deux décimales au maximum.");

            fiche ??= new Psychiatre { UserId = compte.Id };
            fiche.Nom = model.Nom.Trim();
            fiche.Prenom = model.Prenom.Trim();
            fiche.Telephone = model.Telephone?.Trim();
            fiche.Horaires = model.Horaires?.Trim();
            fiche.TarifSeance = tarif;
            fiche.SpecialiteId = model.SpecialiteId.Value;
            compte.NomComplet = $"Dr {fiche.Prenom} {fiche.Nom}";
            if (compte.NomComplet.Length > 150) return Refus("Le nom complet avec le titre dépasse 150 caractères.");
        }
        else
        {
            if (string.IsNullOrWhiteSpace(model.NomComplet)) return Refus("Indiquez le nom complet.");
            compte.NomComplet = model.NomComplet.Trim();
            if (fiche != null)
            {
                if (await FicheUtiliseeAsync(fiche.PsychiatreId))
                    return Refus("Cette fiche a des patients ou des rendez-vous. Désactivez le compte pour conserver son historique.");
                if (!model.RetirerFiche) return Refus("Confirmez le retrait de la fiche psychiatre inutilisée.");
                db.Psychiatres.Remove(fiche);
            }
        }

        compte.Email = email;
        compte.UserName = email;
        var resultat = creation ? await users.CreateAsync(compte, model.MotDePasse!)
            : await users.UpdateAsync(compte);
        if (!resultat.Succeeded) return resultat;

        var retirer = anciens.Where(r => r != model.Role).ToArray();
        if (retirer.Length > 0)
        {
            resultat = await users.RemoveFromRolesAsync(compte, retirer);
            if (!resultat.Succeeded) return resultat;
        }
        if (!anciens.Contains(model.Role))
        {
            resultat = await users.AddToRoleAsync(compte, model.Role);
            if (!resultat.Succeeded) return resultat;
        }

        if (model.Role == RolesCabinet.Psy && fiche != null && fiche.PsychiatreId == 0)
        {
            fiche.UserId = compte.Id;
            db.Psychiatres.Add(fiche);
            await db.SaveChangesAsync();
        }
        if (!creation)
        {
            resultat = await users.UpdateSecurityStampAsync(compte);
            if (!resultat.Succeeded) return resultat;
        }
        await transaction.CommitAsync();
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> ChangerEtatAsync(string acteur, string id, string? version, bool actif)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await AdministrateurActifAsync(acteur)) return Refus("Accès administrateur requis.");
        var compte = await users.FindByIdAsync(id);
        if (compte == null || !VersionValide(compte, version)) return Refus("La liste a changé. Actualisez la page.");
        if (!actif)
        {
            var autorisation = await AutoriserRetraitAsync(acteur, id);
            if (!autorisation.Succeeded) return autorisation;
        }
        compte.Actif = actif;
        var resultat = await users.UpdateSecurityStampAsync(compte);
        if (resultat.Succeeded) await transaction.CommitAsync();
        return resultat;
    }

    public async Task<IdentityResult> SupprimerAsync(string acteur, string id, string? version)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await AdministrateurActifAsync(acteur)) return Refus("Accès administrateur requis.");
        var compte = await users.FindByIdAsync(id);
        if (compte == null || !VersionValide(compte, version)) return Refus("Le compte a changé. Rouvrez sa fiche.");
        var autorisation = await AutoriserRetraitAsync(acteur, id);
        if (!autorisation.Succeeded) return autorisation;

        if (await db.AuditLogs.AnyAsync(a => a.UserId == id))
            return Refus("Ce compte figure dans le journal d’audit. Désactivez-le pour conserver l’historique.");
        var fiche = await db.Psychiatres.SingleOrDefaultAsync(p => p.UserId == id);
        if (fiche != null)
        {
            if (await FicheUtiliseeAsync(fiche.PsychiatreId))
                return Refus("Ce psychiatre possède des patients ou des rendez-vous. Désactivez son compte.");
            db.Psychiatres.Remove(fiche);
            await db.SaveChangesAsync();
        }

        var resultat = await users.DeleteAsync(compte);
        if (resultat.Succeeded) await transaction.CommitAsync();
        return resultat;
    }
}
