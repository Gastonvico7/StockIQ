using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockIQ.Application.Features.Movimientos.Commands;
using StockIQ.Application.Features.Movimientos.Queries;
using System.Security.Claims;

namespace StockIQ.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class MovimientosController : ControllerBase
    {
        private readonly IMediator _mediator;

        public MovimientosController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] int? productoId)
        {
            var result = await _mediator.Send(new GetMovimientosQuery { ProductoId = productoId });
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Registrar([FromBody] RegistrarMovimientoCommand command)
        {
            // El responsable sale de la sesión, no de lo que mande el cliente
            var usuario = User.FindFirst(ClaimTypes.Email)?.Value
                          ?? User.FindFirst("email")?.Value
                          ?? User.Identity?.Name;

            if (!string.IsNullOrWhiteSpace(usuario))
                command.UsuarioResponsable = usuario;
            else if (string.IsNullOrWhiteSpace(command.UsuarioResponsable))
                command.UsuarioResponsable = "desconocido";

            try
            {
                var id = await _mediator.Send(command);
                return CreatedAtAction(nameof(GetAll), new { id }, id);
            }
            catch (Exception ex)
            {
                // Mensajes de validación (stock insuficiente, motivo obligatorio, etc.)
                return BadRequest(ex.Message);
            }
        }
    }
}