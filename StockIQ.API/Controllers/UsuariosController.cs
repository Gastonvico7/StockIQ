using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Entities;

namespace StockIQ.API.Controllers
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/[controller]")]
    public class UsuariosController : ControllerBase
    {
        private static readonly string[] RolesValidos = { "Admin", "Empleado" };

        private readonly UserManager<IdentityUser> _userManager;
        private readonly IStockIQDbContext _context;

        public UsuariosController(UserManager<IdentityUser> userManager, IStockIQDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        private bool EsPropia(IdentityUser user)
        {
            var propio = User.FindFirst(ClaimTypes.Email)?.Value
                         ?? User.FindFirst("email")?.Value
                         ?? User.Identity?.Name;
            return !string.IsNullOrEmpty(propio) &&
                   string.Equals(propio, user.Email, StringComparison.OrdinalIgnoreCase);
        }

        // Limpia y valida los datos personales. Devuelve el error o null si está todo bien.
        private static string? ValidarPerfil(string? nombre, string? apellido, string? dni,
            string? telefono, string? domicilio,
            out string n, out string a, out string d, out string t, out string dom)
        {
            n = (nombre ?? "").Trim();
            a = (apellido ?? "").Trim();
            dom = (domicilio ?? "").Trim();
            t = (telefono ?? "").Trim();
            d = new string((dni ?? "").Where(char.IsDigit).ToArray());

            if (n.Length == 0) return "El nombre es obligatorio.";
            if (a.Length == 0) return "El apellido es obligatorio.";
            if (d.Length < 7 || d.Length > 8) return "El DNI debe tener 7 u 8 dígitos.";
            var digitosTel = t.Count(char.IsDigit);
            if (digitosTel < 8 || digitosTel > 15) return "El teléfono debe tener entre 8 y 15 números.";
            if (dom.Length == 0) return "El domicilio es obligatorio.";
            return null;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var perfiles = await _context.PerfilesUsuario.ToListAsync();
            var porUsuario = perfiles.ToDictionary(p => p.UserId);

            var usuarios = new List<object>();
            foreach (var user in _userManager.Users.ToList())
            {
                var roles = await _userManager.GetRolesAsync(user);
                porUsuario.TryGetValue(user.Id, out var perfil);

                usuarios.Add(new
                {
                    email = user.Email,
                    rol = roles.FirstOrDefault() ?? "Sin rol",
                    nombre = perfil?.Nombre ?? "",
                    apellido = perfil?.Apellido ?? "",
                    dni = perfil?.Dni ?? "",
                    telefono = perfil?.Telefono ?? "",
                    domicilio = perfil?.Domicilio ?? ""
                });
            }
            return Ok(usuarios);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CrearUsuarioRequest request)
        {
            if (!RolesValidos.Contains(request.Rol))
                return BadRequest("Rol inválido. Usá Admin o Empleado.");

            if (string.IsNullOrWhiteSpace(request.Email) || !new EmailAddressAttribute().IsValid(request.Email))
                return BadRequest("Ingresá un email válido.");

            var error = ValidarPerfil(request.Nombre, request.Apellido, request.Dni, request.Telefono,
                request.Domicilio, out var nombre, out var apellido, out var dni, out var telefono, out var domicilio);
            if (error != null) return BadRequest(error);

            if (await _context.PerfilesUsuario.AnyAsync(p => p.Dni == dni))
                return BadRequest("Ya existe un usuario con ese DNI.");

            var user = new IdentityUser
            {
                UserName = request.Email,
                Email = request.Email,
                EmailConfirmed = true
            };

            var result = await _userManager.CreateAsync(user, request.Password);
            if (!result.Succeeded)
            {
                var errores = string.Join(", ", result.Errors.Select(e => e.Description));
                return BadRequest(errores);
            }

            await _userManager.AddToRoleAsync(user, request.Rol);

            try
            {
                _context.PerfilesUsuario.Add(new PerfilUsuario
                {
                    UserId = user.Id,
                    Nombre = nombre,
                    Apellido = apellido,
                    Dni = dni,
                    Telefono = telefono,
                    Domicilio = domicilio
                });
                await _context.SaveChangesAsync(CancellationToken.None);
            }
            catch
            {
                // Si falla el guardado de los datos, no dejamos un usuario a medias
                await _userManager.DeleteAsync(user);
                return BadRequest("No se pudo guardar los datos del usuario.");
            }

            return Ok();
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromQuery] string email, [FromBody] ActualizarUsuarioRequest request)
        {
            if (string.IsNullOrWhiteSpace(email))
                return BadRequest("Indicá el email del usuario.");

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
                return NotFound("El usuario no existe.");

            if (!RolesValidos.Contains(request.Rol))
                return BadRequest("Rol inválido. Usá Admin o Empleado.");

            var error = ValidarPerfil(request.Nombre, request.Apellido, request.Dni, request.Telefono,
                request.Domicilio, out var nombre, out var apellido, out var dni, out var telefono, out var domicilio);
            if (error != null) return BadRequest(error);

            if (await _context.PerfilesUsuario.AnyAsync(p => p.Dni == dni && p.UserId != user.Id))
                return BadRequest("Ya existe otro usuario con ese DNI.");

            // Cambio de rol
            var rolActual = (await _userManager.GetRolesAsync(user)).FirstOrDefault();
            if (rolActual != request.Rol)
            {
                if (EsPropia(user))
                    return BadRequest("No podés cambiar tu propio rol.");

                if (rolActual == "Admin")
                {
                    var admins = await _userManager.GetUsersInRoleAsync("Admin");
                    if (admins.Count <= 1)
                        return BadRequest("No se puede quitar el rol al único administrador.");
                }

                if (rolActual != null)
                    await _userManager.RemoveFromRoleAsync(user, rolActual);
                await _userManager.AddToRoleAsync(user, request.Rol);
            }

            // Datos personales: se actualizan o, si el usuario es viejo y no tenía, se crean
            var perfil = await _context.PerfilesUsuario.FirstOrDefaultAsync(p => p.UserId == user.Id);
            if (perfil == null)
            {
                perfil = new PerfilUsuario { UserId = user.Id };
                _context.PerfilesUsuario.Add(perfil);
            }
            perfil.Nombre = nombre;
            perfil.Apellido = apellido;
            perfil.Dni = dni;
            perfil.Telefono = telefono;
            perfil.Domicilio = domicilio;

            await _context.SaveChangesAsync(CancellationToken.None);
            return NoContent();
        }

        [HttpDelete]
        public async Task<IActionResult> Delete([FromQuery] string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return BadRequest("Indicá el email del usuario.");

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null)
                return NotFound("El usuario no existe.");

            // No se puede eliminar la propia cuenta
            if (EsPropia(user))
                return BadRequest("No podés eliminar tu propia cuenta.");

            // Siempre tiene que quedar al menos un administrador
            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                var admins = await _userManager.GetUsersInRoleAsync("Admin");
                if (admins.Count <= 1)
                    return BadRequest("No se puede eliminar al único administrador.");
            }

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
                return BadRequest(string.Join(", ", result.Errors.Select(e => e.Description)));

            // Borrar también sus datos personales
            var perfil = await _context.PerfilesUsuario.FirstOrDefaultAsync(p => p.UserId == user.Id);
            if (perfil != null)
            {
                _context.PerfilesUsuario.Remove(perfil);
                await _context.SaveChangesAsync(CancellationToken.None);
            }

            return NoContent();
        }
    }

    public class CrearUsuarioRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Rol { get; set; } = "Empleado";
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Dni { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string Domicilio { get; set; } = string.Empty;
    }

    public class ActualizarUsuarioRequest
    {
        public string Rol { get; set; } = "Empleado";
        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Dni { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string Domicilio { get; set; } = string.Empty;
    }
}