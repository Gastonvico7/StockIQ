using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Enums;

namespace StockIQ.Application.Features.Dashboard.Queries
{
    public class GetDashboardHandler : IRequestHandler<GetDashboardQuery, DashboardDto>
    {
        private const int DiasRitmo = 30;                 // ventana para medir el ritmo de ventas
        private const int DiasAgotan = 7;                 // "se agotan en menos de 7 días"
        private const int DiasBajo = 15;                  // por debajo de esto el stock se considera bajo
        private const int DiasObjetivoReposicion = 30;    // cuántos días de ventas conviene cubrir al reponer

        private readonly IStockIQDbContext _context;

        public GetDashboardHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardDto> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
        {
            var ct = cancellationToken;

            // Fechas en hora argentina
            var hoy = HoraLocal.Hoy;
            var inicioMes = new DateTime(hoy.Year, hoy.Month, 1);
            var inicioMesAnterior = inicioMes.AddMonths(-1);

            // Se compara el mes en curso contra el mismo tramo del mes anterior
            var finComparacion = inicioMesAnterior.AddDays(hoy.Day);
            if (finComparacion > inicioMes) finComparacion = inicioMes;

            var desde30 = hoy.AddDays(-29);              // para el gráfico (incluye hoy)
            var desdeRitmo = hoy.AddDays(-DiasRitmo);    // para el ritmo de ventas (sin hoy)

            // Las ventas se guardan en UTC: para consultar, los límites se pasan a UTC
            var hoyUtc = HoraLocal.AUtc(hoy);
            var inicioMesUtc = HoraLocal.AUtc(inicioMes);
            var inicioMesAnteriorUtc = HoraLocal.AUtc(inicioMesAnterior);
            var finComparacionUtc = HoraLocal.AUtc(finComparacion);
            var desde30Utc = HoraLocal.AUtc(desde30);
            var desdeRitmoUtc = HoraLocal.AUtc(desdeRitmo);

            var productos = await _context.Productos
                .Where(p => p.Activo)
                .ToListAsync(ct);

            // RN25: semáforos según stock mínimo y máximo (se conserva)
            var semaforos = productos.Select(p =>
            {
                string estado;
                if (p.StockActual <= p.StockMinimo) estado = "Critico";
                else if (p.StockActual >= p.StockMaximo) estado = "SobreStock";
                else estado = "Normal";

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

            var ventasActivas = _context.Ventas.Where(v => v.Estado == EstadoVenta.Activa);

            // ---- Ventas ----
            var totalVentasHoy = await ventasActivas
                .Where(v => v.FechaCreacion >= hoyUtc)
                .SumAsync(v => (decimal?)v.Total, ct) ?? 0;

            var ventasMes = await ventasActivas
                .Where(v => v.FechaCreacion >= inicioMesUtc)
                .SumAsync(v => (decimal?)v.Total, ct) ?? 0;

            var cantidadVentasMes = await ventasActivas
                .CountAsync(v => v.FechaCreacion >= inicioMesUtc, ct);

            var ventasComparables = await ventasActivas
                .Where(v => v.FechaCreacion >= inicioMesAnteriorUtc && v.FechaCreacion < finComparacionUtc)
                .SumAsync(v => (decimal?)v.Total, ct) ?? 0;

            decimal? variacion = ventasComparables > 0
                ? (ventasMes - ventasComparables) * 100 / ventasComparables
                : null;

            var ticket = cantidadVentasMes > 0 ? ventasMes / cantidadVentasMes : 0;

            // ---- Ventas por día (últimos 30 días, con los días sin ventas en 0) ----
            // Se agrupa por día argentino, no por día UTC
            var ventasRecientes = await ventasActivas
                .Where(v => v.FechaCreacion >= desde30Utc)
                .Select(v => new { v.FechaCreacion, v.Total })
                .ToListAsync(ct);

            var porDia = ventasRecientes
                .GroupBy(v => HoraLocal.ALocal(v.FechaCreacion).Date)
                .ToDictionary(g => g.Key, g => g.Sum(v => v.Total));

            var ventas30 = Enumerable.Range(0, 30)
                .Select(i => desde30.AddDays(i))
                .Select(d => new PuntoVentaDto
                {
                    Fecha = d,
                    Total = porDia.TryGetValue(d, out var totalDia) ? totalDia : 0
                })
                .ToList();

            // ---- Ventas por canal (últimos 30 días) ----
            var canalesRaw = await ventasActivas
                .Where(v => v.FechaCreacion >= desde30Utc)
                .GroupBy(v => v.Canal)
                .Select(g => new { Canal = g.Key, Total = g.Sum(v => v.Total) })
                .ToListAsync(ct);

            var canales = canalesRaw
                .GroupBy(x => NombreCanal(x.Canal))
                .Select(g => new CanalDto { Canal = g.Key, Total = g.Sum(x => x.Total) })
                .OrderByDescending(c => c.Total)
                .ToList();

            // ---- Top 5 del mes (por unidades) ----
            var topRaw = await _context.VentaDetalles
                .Where(d => d.Venta.Estado == EstadoVenta.Activa && d.Venta.FechaCreacion >= inicioMesUtc)
                .GroupBy(d => new { d.ProductoId, d.Producto.Nombre })
                .Select(g => new { g.Key.Nombre, Unidades = g.Sum(d => d.Cantidad) })
                .OrderByDescending(x => x.Unidades)
                .Take(5)
                .ToListAsync(ct);

            var top = topRaw
                .Select(x => new TopProductoDto { Nombre = x.Nombre, Unidades = x.Unidades })
                .ToList();

            // ---- Ritmo de ventas por producto (últimos 30 días) ----
            var vendidas = await _context.VentaDetalles
                .Where(d => d.Venta.Estado == EstadoVenta.Activa
                            && d.Venta.FechaCreacion >= desdeRitmoUtc
                            && d.Venta.FechaCreacion < hoyUtc)
                .GroupBy(d => d.ProductoId)
                .Select(g => new { ProductoId = g.Key, Unidades = g.Sum(d => d.Cantidad) })
                .ToListAsync(ct);

            var ritmo = vendidas.ToDictionary(x => x.ProductoId, x => x.Unidades / (double)DiasRitmo);

            var analisis = productos.Select(p =>
            {
                ritmo.TryGetValue(p.Id, out var diaria);
                int? dias = diaria > 0 ? (int)Math.Floor(p.StockActual / diaria) : null;

                var critico = p.StockActual <= p.StockMinimo || (dias.HasValue && dias.Value < DiasAgotan);
                var bajo = !critico && dias.HasValue && dias.Value <= DiasBajo;

                var sugerido = diaria > 0
                    ? Math.Max(0, (int)Math.Ceiling(diaria * DiasObjetivoReposicion) - p.StockActual)
                    : Math.Max(0, p.StockMaximo - p.StockActual);

                return new ProductoAlertaDto
                {
                    Id = p.Id,
                    Nombre = p.Nombre,
                    StockActual = p.StockActual,
                    StockMinimo = p.StockMinimo,
                    DiasCobertura = dias,
                    SugeridoReponer = sugerido,
                    Estado = critico ? "critico" : bajo ? "bajo" : "ok"
                };
            }).ToList();

            var alertas = analisis
                .Where(a => a.Estado != "ok")
                .OrderBy(a => a.Estado == "critico" ? 0 : 1)
                .ThenBy(a => a.DiasCobertura ?? int.MaxValue)
                .ThenBy(a => a.StockActual)
                .Take(8)
                .ToList();

            var seAgotan = analisis
                .Where(a => a.DiasCobertura.HasValue && a.DiasCobertura.Value < DiasAgotan)
                .OrderBy(a => a.DiasCobertura)
                .Take(3)
                .ToList();

            // ---- Pedidos pendientes (se conserva) ----
            var pedidosPendientes = await _context.Pedidos
                .CountAsync(p => p.Estado == EstadoPedido.Pendiente ||
                                 p.Estado == EstadoPedido.RecibidoParcial, ct);

            return new DashboardDto
            {
                TotalProductos = productos.Count,
                ProductosCriticos = semaforos.Count(s => s.Estado == "Critico"),
                ProductosNormales = semaforos.Count(s => s.Estado == "Normal"),
                ProductosSobreStock = semaforos.Count(s => s.Estado == "SobreStock"),
                TotalVentasHoy = totalVentasHoy,
                PedidosPendientes = pedidosPendientes,
                Semaforos = semaforos,

                VentasMes = ventasMes,
                VariacionPct = variacion,
                TicketPromedio = ticket,
                StockCritico = analisis.Count(a => a.Estado == "critico"),
                ValorInventario = productos.Sum(p => p.StockActual * p.Precio),

                Ventas30Dias = ventas30,
                VentasPorCanal = canales,
                TopProductos = top,
                AlertasStock = alertas,
                SeAgotan = seAgotan
            };
        }

        private static string NombreCanal(string? canal) => canal switch
        {
            "TiendaNube" => "Tienda Nube",
            "Empretienda" => "Empretienda",
            "MercadoLibre" => "Mercado Libre",
            _ => "Mostrador"
        };
    }
}