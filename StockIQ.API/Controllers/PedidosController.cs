using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockIQ.Application.Features.Pedidos.Commands;
using StockIQ.Application.Features.Pedidos.Queries;

namespace StockIQ.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class PedidosController : ControllerBase
    {
        private readonly IMediator _mediator;

        public PedidosController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var result = await _mediator.Send(new GetPedidosQuery());
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Generar([FromBody] GenerarPedidoCommand command)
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

        [HttpPut("{id}/recepcion")]
        public async Task<IActionResult> ConfirmarRecepcion(int id, [FromBody] ConfirmarRecepcionCommand command)
        {
            try
            {
                command.PedidoId = id;
                var result = await _mediator.Send(command);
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
