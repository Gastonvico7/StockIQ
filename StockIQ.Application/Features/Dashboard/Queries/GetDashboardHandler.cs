using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Enums;

namespace StockIQ.Application.Features.Dashboard.Queries
{
    public class GetDashboardHandler : IRequestHandler<GetDashboardQuery, DashboardDto>
    {
        private readonly IStockIQDbContext _context;

        public GetDashboardHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardDto> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
        {
            var productos = await _context.Productos
                .Where(p => p.Activo)
                .ToListAsync(cancellationToken);

            // RN25: semáforos según stock mínimo y máximo
            var semaforos = productos.Select(p =>
            {
                string estado;
                if (p.StockActual <= p.StockMinimo)
                    estado = "Critico";
                else if (p.StockActual >= p.StockMaximo)
                    estado = "SobreStock";
                else
                    estado = "Normal";

                return new ProductoSemaforoDto
                {
                    Id = p.Id,
                    Nombre = p.Nombre,
                    StockActual = p.StockActual,
                    StockMinimo = p.StockMinimo,
                    StockMaximo = p.StockMaximo,
                    Estado = estado
                };
            }).ToList();

            // Ventas de hoy
            var hoy = DateTime.UtcNow.Date;
            var totalVentasHoy = await _context.Ventas
                .Where(v => v.Estado == EstadoVenta.Activa && v.FechaCreacion >= hoy)
                .SumAsync(v => v.Total, cancellationToken);

            // Pedidos pendientes
            var pedidosPendientes = await _context.Pedidos
                .CountAsync(p => p.Estado == EstadoPedido.Pendiente ||
                                 p.Estado == EstadoPedido.RecibidoParcial, cancellationToken);

            return new DashboardDto
            {
                TotalProductos = productos.Count,
                ProductosCriticos = semaforos.Count(s => s.Estado == "Critico"),
                ProductosNormales = semaforos.Count(s => s.Estado == "Normal"),
                ProductosSobreStock = semaforos.Count(s => s.Estado == "SobreStock"),
                TotalVentasHoy = totalVentasHoy,
                PedidosPendientes = pedidosPendientes,
                Semaforos = semaforos
            };
        }
    }
}