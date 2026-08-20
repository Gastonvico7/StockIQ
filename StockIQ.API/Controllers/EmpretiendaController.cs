using MediatR;
using Microsoft.AspNetCore.Mvc;
using StockIQ.Application.Features.Webhooks.Commands;
using System.Text.Json;

namespace StockIQ.API.Controllers
{
    [ApiController]
    [Route("api/webhooks/empretienda")]
    public class EmpretiendaController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ILogger<EmpretiendaController> _logger;

        public EmpretiendaController(IMediator mediator, ILogger<EmpretiendaController> logger)
        {
            _mediator = mediator;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> RecibirNotificacion([FromBody] JsonElement payload)
        {
            try
            {
                var evento = payload.TryGetProperty("event", out var ev) ? ev.GetString() : "";

                _logger.LogInformation("Webhook Empretienda recibido - evento: {evento}", evento);

                // Solo procesamos nuevas órdenes
                if (evento != "order.created" && evento != "order.paid") return Ok();

                var items = new List<ItemVentaExterna>();

                if (payload.TryGetProperty("order", out var order) &&
                    order.TryGetProperty("products", out var productos))
                {
                    foreach (var prod in productos.EnumerateArray())
                    {
                        var sku = prod.TryGetProperty("sku", out var skuProp)
                            ? skuProp.GetString() ?? "" : "";

                        var cantidad = prod.TryGetProperty("quantity", out var qty)
                            ? qty.GetInt32() : 1;

                        if (!string.IsNullOrEmpty(sku))
                            items.Add(new ItemVentaExterna { CodigoProducto = sku, Cantidad = cantidad });
                    }
                }

                if (items.Any())
                {
                    var ordenId = payload.TryGetProperty("id", out var idProp)
                        ? idProp.ToString() : DateTime.UtcNow.Ticks.ToString();

                    await _mediator.Send(new ProcesarVentaExternaCommand
                    {
                        Canal = "Empretienda",
                        OrdenId = ordenId,
                        Items = items
                    });
                }

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error procesando webhook de Empretienda");
                return Ok(); // Siempre devolvemos 200
            }
        }
    }
}