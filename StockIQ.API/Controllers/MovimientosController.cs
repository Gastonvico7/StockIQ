using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockIQ.Application.Features.Movimientos.Commands;
using StockIQ.Application.Features.Movimientos.Queries;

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
    }
}
