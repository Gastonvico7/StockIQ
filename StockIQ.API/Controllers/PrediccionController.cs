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

        [HttpGet]
        public async Task<IActionResult> GetPrediccion([FromQuery] int productoId, [FromQuery] int mes)
        {
            try
            {
                var result = await _mediator.Send(new GetPrediccionQuery
                {
                    ProductoId = productoId,
                    Mes = mes
                });
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
