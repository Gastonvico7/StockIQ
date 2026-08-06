using MediatR;

namespace StockIQ.Application.Features.Ventas.Commands
{
    public class RegistrarVentaCommand : IRequest<int>
    {
        public string? ClienteNombre { get; set; }
        public string UsuarioVendedor { get; set; } = string.Empty;
        public List<VentaDetalleDto> Detalles { get; set; } = new();
    }

    public class VentaDetalleDto
    {
        public int ProductoId { get; set; }
        public int Cantidad { get; set; }
    }
}
