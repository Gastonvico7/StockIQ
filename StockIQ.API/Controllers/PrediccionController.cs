using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockIQ.Application.Features.Prediccion.Queries;

namespace StockIQ.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class PrediccionController : ControllerBase
    {
        private readonly IMediator _mediator;

        public PrediccionController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // Un solo producto (se mantiene por compatibilidad)
        [HttpGet]
        public async Task<IActionResult> GetPrediccion([FromQuery] int productoId, [FromQuery] int mes)
        {
            var result = await _mediator.Send(new GetPrediccionQuery
            {
                ProductoId = productoId,
                Mes = mes
            });
            return Ok(result);
        }

        // Todos los productos activos en una sola consulta
        [HttpGet("todas")]
        public async Task<IActionResult> GetTodas([FromQuery] int mes, [FromQuery] bool forzar = false)
        {
            if (mes < 1 || mes > 12)
                return BadRequest("El mes debe estar entre 1 y 12.");

            var result = await _mediator.Send(new GetPrediccionesQuery
            {
                Mes = mes,
                Forzar = forzar
            });
            return Ok(result);
        }
    }
}