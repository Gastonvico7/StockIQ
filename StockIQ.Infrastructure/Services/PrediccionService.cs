using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Data;
using StockIQ.Application.Features.Prediccion.Queries;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Enums;

namespace StockIQ.Infrastructure.Services
{
    // Una fila = las unidades vendidas de un producto en un mes
    public class FilaMensual
    {
        public string MesTexto { get; set; } = "1";   // el mes se trata como categoría (estacionalidad)
        public float Tendencia { get; set; }          // años transcurridos desde el primer mes con datos
        public float Cantidad { get; set; }
    }

    public class PrediccionDemanda
    {
        [ColumnName("Score")]
        public float CantidadPredicha { get; set; }
    }

    public class PrediccionService : IPrediccionService
    {
        private const int HorizonteAlertaDias = 7;   // la alerta salta si el stock no cubre estos días
        private const int MesesMinimos = 6;          // meses con ventas necesarios para predecir

        // Lo calculado se guarda en memoria unos minutos (compartido entre pedidos)
        private static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(10);
        private static readonly SemaphoreSlim Bloqueo = new(1, 1);
        private static readonly ConcurrentDictionary<int, (DateTime Hora, Dictionary<int, (float Demanda, float DemandaActual)> Datos)> Memoria = new();

        private readonly IStockIQDbContext _context;

        public PrediccionService(IStockIQDbContext context)
        {
            _context = context;
        }

        private record MesVenta(int Year, int Month, int Total);

        // ---------- Un solo producto ----------
        public async Task<float> PredecirDemanda(int productoId, int mes)
        {
            var hoy = DateTime.UtcNow;
            var inicioMesActual = new DateTime(hoy.Year, hoy.Month, 1);
            var desde = inicioMesActual.AddMonths(-36);

            // Ventas por mes de los últimos 3 años, sin el mes en curso (está incompleto)
            var porMes = await _context.VentaDetalles
                .Where(vd => vd.ProductoId == productoId
                             && vd.Venta.Estado == EstadoVenta.Activa
                             && vd.Venta.FechaCreacion >= desde
                             && vd.Venta.FechaCreacion < inicioMesActual)
                .GroupBy(vd => new { vd.Venta.FechaCreacion.Year, vd.Venta.FechaCreacion.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(vd => vd.Cantidad) })
                .ToListAsync();

            var lista = porMes.Select(x => new MesVenta(x.Year, x.Month, (int)x.Total)).ToList();
            return Calcular(lista, mes, hoy).Demanda;
        }

        public async Task<bool> AlertaQuiebreStock(int productoId)
        {
            var producto = await _context.Productos.FirstOrDefaultAsync(p => p.Id == productoId);
            if (producto == null) return false;

            var demandaMes = await PredecirDemanda(productoId, DateTime.UtcNow.Month);
            if (demandaMes < 0) return false;   // datos insuficientes

            // Alerta si el stock no alcanza para la demanda prevista de los próximos días
            var demandaHorizonte = demandaMes / 30f * HorizonteAlertaDias;
            return producto.StockActual < demandaHorizonte;
        }

        // ---------- Todos los productos de una sola vez ----------
        public async Task<List<PrediccionDto>> PredecirTodos(int mes, bool forzar = false)
        {
            // El stock se lee siempre actualizado; lo que se guarda en memoria es solo la demanda calculada
            var productos = await _context.Productos
                .AsNoTracking()
                .Where(p => p.Activo)
                .ToListAsync();

            var demandas = await ObtenerDemandas(mes, forzar);

            return productos.Select(p =>
            {
                var d = demandas.TryGetValue(p.Id, out var guardada) ? guardada : (Demanda: -1f, DemandaActual: -1f);

                // Alerta: el stock no alcanza para la demanda prevista de los próximos días
                var alerta = d.DemandaActual >= 0
                             && p.StockActual < d.DemandaActual / 30f * HorizonteAlertaDias;

                return new PrediccionDto
                {
                    ProductoId = p.Id,
                    ProductoNombre = p.Nombre,
                    Mes = mes,
                    DemandaPredicha = d.Demanda,
                    AlertaQuiebre = alerta,
                    StockActual = p.StockActual,
                    DatosInsuficientes = d.Demanda < 0
                };
            }).ToList();
        }

        private async Task<Dictionary<int, (float Demanda, float DemandaActual)>> ObtenerDemandas(int mes, bool forzar)
        {
            if (!forzar && Memoria.TryGetValue(mes, out var guardado) && DateTime.UtcNow - guardado.Hora < Vigencia)
                return guardado.Datos;

            await Bloqueo.WaitAsync();
            try
            {
                // Si otro pedido ya lo calculó mientras esperábamos, se reutiliza
                if (!forzar && Memoria.TryGetValue(mes, out var recien) && DateTime.UtcNow - recien.Hora < Vigencia)
                    return recien.Datos;

                var datos = await CalcularTodas(mes);
                Memoria[mes] = (DateTime.UtcNow, datos);
                return datos;
            }
            finally
            {
                Bloqueo.Release();
            }
        }

        private async Task<Dictionary<int, (float Demanda, float DemandaActual)>> CalcularTodas(int mes)
        {
            var hoy = DateTime.UtcNow;
            var inicioMesActual = new DateTime(hoy.Year, hoy.Month, 1);
            var desde = inicioMesActual.AddMonths(-36);

            // UNA sola consulta con las ventas por mes de todos los productos
            var filas = await _context.VentaDetalles
                .Where(vd => vd.Venta.Estado == EstadoVenta.Activa
                             && vd.Venta.FechaCreacion >= desde
                             && vd.Venta.FechaCreacion < inicioMesActual)
                .GroupBy(vd => new { vd.ProductoId, vd.Venta.FechaCreacion.Year, vd.Venta.FechaCreacion.Month })
                .Select(g => new { g.Key.ProductoId, g.Key.Year, g.Key.Month, Total = g.Sum(vd => vd.Cantidad) })
                .ToListAsync();

            var porProducto = filas
                .GroupBy(f => f.ProductoId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(f => new MesVenta(f.Year, f.Month, (int)f.Total)).ToList());

            // Se entrena un modelo por producto, en paralelo (solo cálculo: no se toca la base)
            var resultado = new ConcurrentDictionary<int, (float Demanda, float DemandaActual)>();
            Parallel.ForEach(
                porProducto,
                new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
                par => resultado[par.Key] = Calcular(par.Value, mes, hoy));

            return new Dictionary<int, (float Demanda, float DemandaActual)>(resultado);
        }

        // ---------- Cálculo de un producto ----------
        // Con un solo modelo se predicen el mes pedido y el mes actual (para la alerta).
        // Devuelve -1 en lo que no se puede estimar.
        private static (float Demanda, float DemandaActual) Calcular(List<MesVenta> porMes, int mes, DateTime hoy)
        {
            // RN22: sin historial suficiente
            if (porMes.Count < MesesMinimos) return (-1f, -1f);

            // Índice de mes = año * 12 + (mes - 1)
            var indiceActual = hoy.Year * 12 + (hoy.Month - 1);
            var primero = porMes.Min(x => x.Year * 12 + (x.Month - 1));
            var ultimo = indiceActual - 1;

            var totales = porMes.ToDictionary(x => x.Year * 12 + (x.Month - 1), x => x.Total);

            // Todos los meses entre el primero y el último; los meses sin ventas cuentan como 0
            var filas = new List<FilaMensual>();
            for (var idx = primero; idx <= ultimo; idx++)
            {
                totales.TryGetValue(idx, out var total);
                filas.Add(new FilaMensual
                {
                    MesTexto = (idx % 12 + 1).ToString(),
                    Tendencia = (idx - primero) / 12f,
                    Cantidad = total
                });
            }

            // Si el modelo nunca vio un mes, no puede estimarlo
            var vistos = filas.Select(f => f.MesTexto).ToHashSet();
            var puedeMes = vistos.Contains(mes.ToString());
            var puedeActual = vistos.Contains(hoy.Month.ToString());
            if (!puedeMes && !puedeActual) return (-1f, -1f);

            // Cada cálculo usa su propio MLContext: así se puede entrenar en paralelo sin conflictos
            var ml = new MLContext(seed: 0);
            var datos = ml.Data.LoadFromEnumerable(filas);

            // Regresión (SDCA) con el mes codificado como categoría + tendencia
            var pipeline = ml.Transforms.Categorical
                .OneHotEncoding("MesCodificado", nameof(FilaMensual.MesTexto))
                .Append(ml.Transforms.Concatenate("Features", "MesCodificado", nameof(FilaMensual.Tendencia)))
                .Append(ml.Regression.Trainers.Sdca(
                    labelColumnName: nameof(FilaMensual.Cantidad),
                    featureColumnName: "Features",
                    maximumNumberOfIterations: 1000));

            var modelo = pipeline.Fit(datos);
            var motor = ml.Model.CreatePredictionEngine<FilaMensual, PrediccionDemanda>(modelo);

            float Predecir(int m)
            {
                // Próxima vez que ocurre el mes pedido (este año o el siguiente)
                var indiceObjetivo = (indiceActual / 12) * 12 + (m - 1);
                if (indiceObjetivo < indiceActual) indiceObjetivo += 12;

                var prediccion = motor.Predict(new FilaMensual
                {
                    MesTexto = m.ToString(),
                    Tendencia = (indiceObjetivo - primero) / 12f
                });
                return Math.Max(0, prediccion.CantidadPredicha);
            }

            return (puedeMes ? Predecir(mes) : -1f,
                    puedeActual ? Predecir(hoy.Month) : -1f);
        }
    }
}