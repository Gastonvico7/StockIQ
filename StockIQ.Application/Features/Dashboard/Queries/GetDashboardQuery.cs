using MediatR;

namespace StockIQ.Application.Features.Dashboard.Queries
{
    public class GetDashboardQuery : IRequest<DashboardDto>
    {
    }

    public class DashboardDto
    {
        public int TotalProductos { get; set; }
        public int ProductosCriticos { get; set; }
        public int ProductosNormales { get; set; }
        public int ProductosSobreStock { get; set; }
        public decimal TotalVentasHoy { get; set; }
        public int PedidosPendientes { get; set; }
        public List<ProductoSemaforoDto> Semaforos { get; set; } = new();
    }

    public class ProductoSemaforoDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public int StockActual { get; set; }
        public int StockMinimo { get; set; }
        public int StockMaximo { get; set; }
        public string Estado { get; set; } = string.Empty; // Critico, Normal, SobreStock
    }
}
