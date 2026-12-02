using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;
using StockIQ.API.Services;

namespace StockIQ.API.Controllers
{
    [AllowAnonymous]
    [ApiController]
    [Route("api/[controller]")]
    public class CuentaController : ControllerBase
    {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly EmailService _email;
        private readonly IConfiguration _config;
        private readonly ILogger<CuentaController> _logger;

        public CuentaController(UserManager<IdentityUser> userManager, EmailService email,
            IConfiguration config, ILogger<CuentaController> logger)
        {
            _userManager = userManager;
            _email = email;
            _config = config;
            _logger = logger;
        }

        [HttpPost("olvide-contrasena")]
        public async Task<IActionResult> OlvideContrasena([FromBody] OlvideContrasenaRequest request)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(request.Email);
                if (user != null)
                {
                    var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                    var tokenCodificado = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                    var enlace = $"{_config["FrontendUrl"]}/restablecer-contrasena?email={Uri.EscapeDataString(request.Email)}&token={tokenCodificado}";

                    var html = $"<p>Recibimos un pedido para cambiar tu contraseña de StockIQ.</p>" +
                               $"<p><a href=\"{enlace}\">Elegir una contraseña nueva</a></p>" +
                               $"<p>Si no lo pediste vos, ignorá este mensaje.</p>";

                    await _email.EnviarAsync(user.Email!, "Recuperar contraseña - StockIQ", html);
                }
                return Ok();
            }
            catch (Exception ex)
            {
                // El detalle queda solo en el registro del servidor, no se muestra al usuario
                _logger.LogError(ex, "No se pudo enviar el correo de recuperación");
                return StatusCode(500, "No se pudo enviar el correo.");
            }
        }

        [HttpPost("restablecer-contrasena")]
        public async Task<IActionResult> Restablecer([FromBody] RestablecerRequest request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null)
                return BadRequest("El enlace no es válido o venció.");

            string token;
            try
            {
                token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Token));
            }
            catch
            {
                return BadRequest("El enlace no es válido o venció.");
            }

            var result = await _userManager.ResetPasswordAsync(user, token, request.NuevaContrasena);
            if (!result.Succeeded)
            {
                var errores = string.Join(", ", result.Errors.Select(e => e.Description));
                return BadRequest(errores);
            }
            return Ok();
        }
    }

    public class OlvideContrasenaRequest
    {
        public string Email { get; set; } = string.Empty;
    }

    public class RestablecerRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
        public string NuevaContrasena { get; set; } = string.Empty;
    }
}