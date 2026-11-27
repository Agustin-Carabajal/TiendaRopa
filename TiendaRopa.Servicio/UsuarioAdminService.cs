using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TiendaRopa.BD.Datos;

namespace TiendaRopa.Servicio
{
    public class UsuarioAdminService(UserManager<ApplicationUser> userManager)
    {
        public async Task<IReadOnlyList<UsuarioAdminDto>> ListarUsuariosAsync()
        {
            var usuarios = await userManager.Users
                .Include(u => u.Cliente)
                .OrderBy(u => u.Email)
                .ToListAsync();

            var resultado = new List<UsuarioAdminDto>(usuarios.Count);
            foreach (var usuario in usuarios)
            {
                resultado.Add(new UsuarioAdminDto(
                    usuario.Id,
                    usuario.Cliente?.Nombre ?? string.Empty,
                    usuario.Cliente?.Apellido,
                    usuario.Email ?? string.Empty,
                    await userManager.IsInRoleAsync(usuario, "Admin")));
            }

            return resultado;
        }

        public async Task<(bool Ok, string? Error)> HacerAdminAsync(string email)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null) return (false, "No existe una cuenta con ese email.");
            if (!user.EmailConfirmed) return (false, "Esa cuenta todavía no confirmó su email.");
            if (await userManager.IsInRoleAsync(user, "Admin")) return (true, null);

            var r = await userManager.AddToRoleAsync(user, "Admin");
            if (!r.Succeeded) return (false, string.Join("; ", r.Errors.Select(e => e.Description)));

            await userManager.UpdateSecurityStampAsync(user);
            return (true, null);
        }

        public async Task<(bool Ok, string? Error)> QuitarAdminAsync(string userId)
        {
            var admins = await userManager.GetUsersInRoleAsync("Admin");
            if (admins.Count <= 1) return (false, "Tiene que quedar al menos un administrador.");

            var user = await userManager.FindByIdAsync(userId);
            if (user is null) return (false, "Usuario no encontrado.");

            var r = await userManager.RemoveFromRoleAsync(user, "Admin");
            if (!r.Succeeded) return (false, string.Join("; ", r.Errors.Select(e => e.Description)));

            await userManager.UpdateSecurityStampAsync(user);
            return (true, null);
        }
    }

    public sealed record UsuarioAdminDto(string Id, string Nombre, string? Apellido, string Email, bool EsAdmin);
}

