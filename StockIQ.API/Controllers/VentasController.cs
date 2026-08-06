using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockIQ.Application.Features.Ventas.Commands;
using StockIQ.Application.Features.Ventas.Queries;

namespace StockIQ.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class VentasController : ControllerBase
    {
        private readonly IMediator _mediator;

        public VentasController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] DateTime? fechaDesde, [FromQuery] DateTime? fechaHasta)
        {
            var result = await _mediator.Send(new GetVentasQuery
            {
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta
            });
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Registrar([FromBody] RegistrarVentaCommand command)
        {
            try
            {
                var id = await _mediator.Send(command);
                return CreatedAtAction(nameof(GetAll), new { id }, id);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Anular(int id, [FromQuery] string usuarioResponsable)
        {
            try
            {
                var result = await _mediator.Send(new AnularVentaCommand
                {
                    Id = id,
                    UsuarioResponsable = usuarioResponsable
                });
                if (!result) return NotFound();
                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
