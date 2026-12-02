using MediatR;

namespace StockIQ.Application.Features.Ventas.Queries
{
    public class GetVentasQuery : IRequest<List<VentaDto>>
    {
        public DateTime? FechaDesde { get; set; }
        public DateTime? FechaHasta { get; set; }
    }

    public class VentaDto
    {
        public int Id { get; set; }
        public string? ClienteNombre { get; set; }
        public string Estado { get; set; } = string.Empty;
        public string Canal { get; set; } = "Mostrador";
        public decimal Total { get; set; }
        public string UsuarioVendedor { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; }
        public List<VentaDetalleDto> Detalles { get; set; } = new();
    }

    public class VentaDetalleDto
    {
        public string ProductoNombre { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }
    }
}