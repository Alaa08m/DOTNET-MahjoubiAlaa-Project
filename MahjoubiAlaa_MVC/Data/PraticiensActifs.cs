using MahjoubiAlaa_MVC.Entity;
using MahjoubiAlaa_MVC.ViewModels;

namespace MahjoubiAlaa_MVC.Data;

public static class PraticiensActifs
{
    // Conserver les anciennes fiches dans l'historique, mais filtrer les nouvelles affectations.
    public static IQueryable<Psychiatre> PsychiatresActifs(this ApplicationDbContext db, int? conserver = null)
    {
        var comptes = from u in db.Users
                      join lien in db.UserRoles on u.Id equals lien.UserId
                      join role in db.Roles on lien.RoleId equals role.Id
                      where u.Actif && role.Name == RolesCabinet.Psy
                      select u.Id;

        return db.Psychiatres.Where(p => p.PsychiatreId == conserver ||
            (p.UserId != null && comptes.Contains(p.UserId)));
    }
}
