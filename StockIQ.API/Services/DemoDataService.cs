using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Entities;
using StockIQ.Domain.Enums;

namespace StockIQ.API.Services
{
    public class DemoResultado
    {
        public int Ventas { get; set; }
        public int Productos { get; set; }
        public DateTime Desde { get; set; }
        public DateTime Hasta { get; set; }
    }

    public class DemoDataService
    {
        private const string MarcaCliente = "Demo";
        private const string MarcaVendedor = "demo";
        private const int MesesHistorial = 24;

        // Estacionalidad por mes (enero a diciembre): picos en mayo, noviembre y diciembre
        private static readonly double[] Estacionalidad =
            { 0.90, 0.80, 0.85, 0.90, 1.50, 1.20, 1.00, 1.10, 0.95, 1.20, 1.80, 2.00 };

        // Ventanas de días donde se concentran las ventas de cada evento (Hot Sale, Black Friday, Navidad)
        private static readonly Dictionary<int, (int Desde, int Hasta)> Eventos = new()
        {
            [5] = (12, 14),
            [11] = (24, 30),
            [12] = (18, 24)
        };

        // Días de stock que se le asignan a cada producto para que la demo muestre distintos estados
        private static readonly int[] DiasDeStock = { 3, 5, 9, 25, 40, 20, 12, 30, 55, 15 };

        private static readonly (string Canal, double Peso)[] Canales =
            { ("Mostrador", 0.55), ("Empretienda", 0.25), ("TiendaNube", 0.20) };

        private readonly IStockIQDbContext _context;

        public DemoDataService(IStockIQDbContext context)
        {
            _context = context;
        }

        public Task<int> Contar() =>
            _context.Ventas.CountAsync(v => v.ClienteNombre == MarcaCliente && v.UsuarioVendedor == MarcaVendedor);

        public async Task<int> Borrar(CancellationToken ct)
        {
            await _context.VentaDetalles
                .Where(d => d.Venta.ClienteNombre == MarcaCliente && d.Venta.UsuarioVendedor == MarcaVendedor)
                .ExecuteDeleteAsync(ct);

            return await _context.Ventas
                .Where(v => v.ClienteNombre == MarcaCliente && v.UsuarioVendedor == MarcaVendedor)
                .ExecuteDeleteAsync(ct);
        }

        public async Task<DemoResultado> Cargar(bool ajustarStock, CancellationToken ct)
        {
            await Borrar(ct);   // si ya había datos de demostración, se reemplazan

            var productos = await _context.Productos
                .AsNoTracking()
                .Where(p => p.Activo)
                .OrderBy(p => p.Id)
                .ToListAsync(ct);

            var hoy = DateTime.UtcNow;
            var inicioMesActual = new DateTime(hoy.Year, hoy.Month, 1);
            var lote = new List<(Venta Venta, DateTime Fecha)>();
            var demandaDiaria = new Dictionary<int, double>();
            var total = 0;

            foreach (var p in productos)
            {
                var rnd = new Random(1000 + p.Id);

                // Los productos baratos venden más unidades que los caros
                var baseMensual = Math.Clamp((double)(6_000_000m / Math.Max(1000m, p.Precio)), 4, 90);
                baseMensual *= 0.8 + rnd.NextDouble() * 0.5;   // cada producto tiene su propio ritmo

                double ultimos3Meses = 0;

                for (var i = MesesHistorial; i >= 0; i--)
                {
                    var inicioMes = inicioMesActual.AddMonths(-i);
                    var diasDelMes = DateTime.DaysInMonth(inicioMes.Year, inicioMes.Month);

                    // El mes en curso solo llega hasta ayer
                    var maxDia = i == 0 ? Math.Max(1, hoy.Day - 1) : diasDelMes;
                    if (i == 0 && hoy.Day == 1) continue;

                    var factor = Estacionalidad[inicioMes.Month - 1];
                    var tendencia = 1 + 0.015 * (MesesHistorial - i);   // crecimiento de ~1,5% por mes
                    var ruido = 0.85 + rnd.NextDouble() * 0.30;
                    var proporcion = maxDia / (double)diasDelMes;

                    var unidades = Math.Max(1, (int)Math.Round(baseMensual * factor * tendencia * ruido * proporcion));
                    if (i >= 1 && i <= 3) ultimos3Meses += unidades;

                    var restantes = unidades;
                    while (restantes > 0)
                    {
                        var cantidad = Math.Min(restantes, rnd.Next(1, 4));
                        restantes -= cantidad;

                        var fecha = inicioMes
                            .AddDays(ElegirDia(rnd, inicioMes.Month, maxDia) - 1)
                            .AddHours(rnd.Next(9, 21))
                            .AddMinutes(rnd.Next(60));

                        var venta = new Venta
                        {
                            ClienteNombre = MarcaCliente,
                            UsuarioVendedor = MarcaVendedor,
                            Estado = EstadoVenta.Activa,
                            Canal = ElegirCanal(rnd),
                            Total = cantidad * p.Precio,
                            FechaCreacion = fecha
                        };
                        venta.Detalles.Add(new VentaDetalle
                        {
                            ProductoId = p.Id,
                            Cantidad = cantidad,
                            PrecioUnitario = p.Precio,
                            FechaCreacion = fecha
                        });

                        lote.Add((venta, fecha));
                        total++;

                        if (lote.Count >= 400) await Guardar(lote, ct);
                    }
                }

                demandaDiaria[p.Id] = ultimos3Meses / 90.0;
            }

            await Guardar(lote, ct);

            if (ajustarStock) await AjustarStock(demandaDiaria, ct);

            return new DemoResultado
            {
                Ventas = total,
                Productos = productos.Count,
                Desde = inicioMesActual.AddMonths(-MesesHistorial),
                Hasta = hoy.Date
            };
        }

        private async Task Guardar(List<(Venta Venta, DateTime Fecha)> lote, CancellationToken ct)
        {
            if (lote.Count == 0) return;

            _context.Ventas.AddRange(lote.Select(x => x.Venta));
            await _context.SaveChangesAsync(ct);

            // Si el contexto pisó la fecha al insertar, se vuelve a poner la fecha simulada
            var corregir = false;
            foreach (var (venta, fecha) in lote)
            {
                if (venta.FechaCreacion != fecha)
                {
                    venta.FechaCreacion = fecha;
                    corregir = true;
                }
            }
            if (corregir) await _context.SaveChangesAsync(ct);

            (_context as DbContext)?.ChangeTracker.Clear();
            lote.Clear();
        }

        // Deja el stock y los mínimos/máximos coherentes con el ritmo de venta, para que la demo tenga variedad
        private async Task AjustarStock(Dictionary<int, double> demandaDiaria, CancellationToken ct)
        {
            var productos = await _context.Productos
                .Where(p => p.Activo)
                .OrderBy(p => p.Id)
                .ToListAsync(ct);

            var n = 0;
            foreach (var p in productos)
            {
                if (!demandaDiaria.TryGetValue(p.Id, out var diaria) || diaria <= 0) continue;

                var dias = DiasDeStock[n % DiasDeStock.Length];
                n++;

                p.DemandaPromedioDiaria = (float)diaria;
                p.StockMinimo = Math.Max(1, (int)Math.Ceiling(diaria * 7));
                p.StockMaximo = Math.Max(p.StockMinimo + 5, (int)Math.Ceiling(diaria * 45));
                p.StockActual = Math.Max(1, (int)Math.Round(diaria * dias));
                p.FechaModificacion = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(ct);
        }

        private static int ElegirDia(Random rnd, int mes, int maxDia)
        {
            // Solo se usa la ventana del evento si ya ocurrió dentro del período a generar
            if (Eventos.TryGetValue(mes, out var ev) && ev.Desde <= maxDia && rnd.NextDouble() < 0.4)
                return rnd.Next(ev.Desde, Math.Min(ev.Hasta, maxDia) + 1);

            return rnd.Next(1, maxDia + 1);
        }

        private static string ElegirCanal(Random rnd)
        {
            var x = rnd.NextDouble();
            var acumulado = 0.0;
            foreach (var (canal, peso) in Canales)
            {
                acumulado += peso;
                if (x <= acumulado) return canal;
            }
            return "Mostrador";
        }
    }
}