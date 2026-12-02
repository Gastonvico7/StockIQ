using MediatR;

namespace StockIQ.Application.Features.Dashboard.Queries
{
    public class GetDashboardQuery : IRequest<DashboardDto>
    {
    }

    public class DashboardDto
    {
        // Campos originales
        public int TotalProductos { get; set; }
        public int ProductosCriticos { get; set; }
        public int ProductosNormales { get; set; }
        public int ProductosSobreStock { get; set; }
        public decimal TotalVentasHoy { get; set; }
        public int PedidosPendientes { get; set; }
        public List<ProductoSemaforoDto> Semaforos { get; set; } = new();

        // Tarjetas
        public decimal VentasMes { get; set; }
        public decimal? VariacionPct { get; set; }
        public decimal TicketPromedio { get; set; }
        public int StockCritico { get; set; }
        public decimal ValorInventario { get; set; }

        // Gráficos y listas
        public List<PuntoVentaDto> Ventas30Dias { get; set; } = new();
        public List<CanalDto> VentasPorCanal { get; set; } = new();
        public List<TopProductoDto> TopProductos { get; set; } = new();
        public List<ProductoAlertaDto> AlertasStock { get; set; } = new();
        public List<ProductoAlertaDto> SeAgotan { get; set; } = new();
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

    public class PuntoVentaDto
    {
        public DateTime Fecha { get; set; }
        public decimal Total { get; set; }
    }

    public class CanalDto
    {
        public string Canal { get; set; } = string.Empty;
        public decimal Total { get; set; }
    }

    public class TopProductoDto
    {
        public string Nombre { get; set; } = string.Empty;
        public int Unidades { get; set; }
    }

    public class ProductoAlertaDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public int StockActual { get; set; }
        public int StockMinimo { get; set; }
        public int? DiasCobertura { get; set; }
        public int SugeridoReponer { get; set; }
        public string Estado { get; set; } = "critico";   // critico | bajo
    }
}