using MediatR;

namespace StockIQ.Application.Features.Pedidos.Commands
{
    public class GenerarPedidoCommand : IRequest<int>
    {
        public int ProveedorId { get; set; }
        public string? Observaciones { get; set; }
        public string UsuarioSolicitante { get; set; } = string.Empty;
        public List<PedidoDetalleDto> Detalles { get; set; } = new();
    }

    public class PedidoDetalleDto
    {
        public int ProductoId { get; set; }
        public int CantidadSolicitada { get; set; }
    }
}
