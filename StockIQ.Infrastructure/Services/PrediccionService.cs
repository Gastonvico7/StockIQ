using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Data;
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

        private readonly IStockIQDbContext _context;
        private readonly MLContext _mlContext;

        public PrediccionService(IStockIQDbContext context)
        {
            _context = context;
            _mlContext = new MLContext(seed: 0);
        }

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

            // RN22: sin historial suficiente
            if (porMes.Count < MesesMinimos) return -1;

            // Índice de mes = año * 12 + (mes - 1)
            var indiceActual = hoy.Year * 12 + (hoy.Month - 1);
            var primero = porMes.Min(x => x.Year * 12 + (x.Month - 1));
            var ultimo = indiceActual - 1;

            // Todos los meses entre el primero y el último; los meses sin ventas cuentan como 0
            var filas = new List<FilaMensual>();
            for (var idx = primero; idx <= ultimo; idx++)
            {
                var anio = idx / 12;
                var m = idx % 12 + 1;
                var total = porMes.FirstOrDefault(x => x.Year == anio && x.Month == m)?.Total ?? 0;

                filas.Add(new FilaMensual
                {
                    MesTexto = m.ToString(),
                    Tendencia = (idx - primero) / 12f,
                    Cantidad = total
                });
            }

            // Si el modelo nunca vio el mes pedido, no puede estimarlo
            if (!filas.Any(f => f.MesTexto == mes.ToString())) return -1;

            // Próxima vez que ocurre el mes pedido (este año o el siguiente)
            var indiceObjetivo = (indiceActual / 12) * 12 + (mes - 1);
            if (indiceObjetivo < indiceActual) indiceObjetivo += 12;
            var tendenciaObjetivo = (indiceObjetivo - primero) / 12f;

            var datos = _mlContext.Data.LoadFromEnumerable(filas);

            // Regresión (SDCA) con el mes codificado como categoría + tendencia
            var pipeline = _mlContext.Transforms.Categorical
                .OneHotEncoding("MesCodificado", nameof(FilaMensual.MesTexto))
                .Append(_mlContext.Transforms.Concatenate("Features", "MesCodificado", nameof(FilaMensual.Tendencia)))
                .Append(_mlContext.Regression.Trainers.Sdca(
                    labelColumnName: nameof(FilaMensual.Cantidad),
                    featureColumnName: "Features",
                    maximumNumberOfIterations: 1000));

            var modelo = pipeline.Fit(datos);
            var motor = _mlContext.Model.CreatePredictionEngine<FilaMensual, PrediccionDemanda>(modelo);

            var prediccion = motor.Predict(new FilaMensual
            {
                MesTexto = mes.ToString(),
                Tendencia = tendenciaObjetivo
            });

            return Math.Max(0, prediccion.CantidadPredicha);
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
    }
}