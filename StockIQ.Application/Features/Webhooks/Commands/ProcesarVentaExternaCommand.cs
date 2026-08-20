using MediatR;

namespace StockIQ.Application.Features.Webhooks.Commands
{
    public class ProcesarVentaExternaCommand : IRequest<bool>
    {
        public string Canal { get; set; } = string.Empty; // MercadoLibre o Empretienda
        public string OrdenId { get; set; } = string.Empty;
        public List<ItemVentaExterna> Items { get; set; } = new();
    }

    public class ItemVentaExterna
    {
        public string CodigoProducto { get; set; } = string.Empty; // SKU del producto
        public int Cantidad { get; set; }
    }
}