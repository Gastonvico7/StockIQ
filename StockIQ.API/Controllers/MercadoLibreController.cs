using MediatR;
using Microsoft.AspNetCore.Mvc;
using StockIQ.Application.Features.Webhooks.Commands;
using System.Text.Json;

namespace StockIQ.API.Controllers
{
    [ApiController]
    [Route("api/webhooks/mercadolibre")]
    public class MercadoLibreController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ILogger<MercadoLibreController> _logger;

        public MercadoLibreController(IMediator mediator, ILogger<MercadoLibreController> logger)
        {
            _mediator = mediator;
            _logger = logger;
        }

        // ML envía un GET para validar el endpoint al configurarlo
        [HttpGet]
        public IActionResult Validar([FromQuery] string topic, [FromQuery] string id)
        {
            _logger.LogInformation("Validación webhook ML - topic: {topic}, id: {id}", topic, id);
            return Ok();
        }

        // ML envía un POST cuando hay una nueva venta
        [HttpPost]
        public async Task<IActionResult> RecibirNotificacion([FromBody] JsonElement payload)
        {
            try
            {
                var topic = payload.TryGetProperty("topic", out var t) ? t.GetString() : "";
                var resource = payload.TryGetProperty("resource", out var r) ? r.GetString() : "";

                _logger.LogInformation("Webhook ML recibido - topic: {topic}, resource: {resource}", topic, resource);

                // Solo procesamos notificaciones de órdenes
                if (topic != "orders_v2" && topic != "orders") return Ok();

                // Extraer items del payload
                var items = new List<ItemVentaExterna>();

                if (payload.TryGetProperty("order", out var order) &&
                    order.TryGetProperty("order_items", out var orderItems))
                {
                    foreach (var item in orderItems.EnumerateArray())
                    {
                        var sku = item.TryGetProperty("item", out var itemData) &&
                                  itemData.TryGetProperty("seller_sku", out var skuProp)
                                  ? skuProp.GetString() ?? ""
                                  : "";

                        var cantidad = item.TryGetProperty("quantity", out var qty)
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
                        Canal = "MercadoLibre",
                        OrdenId = ordenId,
                        Items = items
                    });
                }

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error procesando webhook de MercadoLibre");
                return Ok(); // Siempre devolvemos 200 a ML para que no reintente
            }
        }
    }
}