using MediatR;

namespace StockIQ.Application.Features.Pedidos.Queries
{
    public class GetPedidosQuery : IRequest<List<PedidoDto>>
    {
    }

    public class PedidoDto
    {
        public int Id { get; set; }
        public string ProveedorNombre { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public string? Observaciones { get; set; }
        public string UsuarioSolicitante { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; }
        public List<PedidoDetalleDto> Detalles { get; set; } = new();
    }

    public class PedidoDetalleDto
    {
        public string ProductoNombre { get; set; } = string.Empty;
        public int CantidadSolicitada { get; set; }
        public int CantidadRecibida { get; set; }
    }
}
