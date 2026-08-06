using Microsoft.ML;
using Microsoft.ML.Data;
using StockIQ.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace StockIQ.Infrastructure.Services
{
    public class DatoVenta
    {
        [LoadColumn(0)] public float Mes { get; set; }
        [LoadColumn(1)] public float ProductoId { get; set; }
        [LoadColumn(2)] public float CantidadVendida { get; set; }
    }

    public class PrediccionDemanda
    {
        [ColumnName("Score")]
        public float CantidadPredicha { get; set; }
    }

    public class PrediccionService : IPrediccionService
    {
        private readonly IStockIQDbContext _context;
        private readonly MLContext _mlContext;

        public PrediccionService(IStockIQDbContext context)
        {
            _context = context;
            _mlContext = new MLContext(seed: 0);
        }

        public async Task<float> PredecirDemanda(int productoId, int mes)
        {
            // Obtener historial de ventas del producto
            var historial = await _context.VentaDetalles
                .Include(vd => vd.Venta)
                .Where(vd => vd.ProductoId == productoId && vd.Venta.Estado == Domain.Enums.EstadoVenta.Activa)
                .GroupBy(vd => vd.Venta.FechaCreacion.Month)
                .Select(g => new DatoVenta
                {
                    Mes = g.Key,
                    ProductoId = productoId,
                    CantidadVendida = g.Sum(vd => vd.Cantidad)
                })
                .ToListAsync();

            // RN22: si no hay suficiente historial, indicarlo
            if (historial.Count < 2)
                return -1; // indica datos insuficientes

            var datos = _mlContext.Data.LoadFromEnumerable(historial);

            // Pipeline de entrenamiento con regresión lineal
            var pipeline = _mlContext.Transforms
                .Concatenate("Features", nameof(DatoVenta.Mes), nameof(DatoVenta.ProductoId))
                .Append(_mlContext.Regression.Trainers.Sdca(
                    labelColumnName: nameof(DatoVenta.CantidadVendida),
                    maximumNumberOfIterations: 100));

            var modelo = pipeline.Fit(datos);

            // Predecir para el mes solicitado
            var motor = _mlContext.Model.CreatePredictionEngine<DatoVenta, PrediccionDemanda>(modelo);

            var prediccion = motor.Predict(new DatoVenta
            {
                Mes = mes,
                ProductoId = productoId
            });

            return Math.Max(0, prediccion.CantidadPredicha);
        }

        public async Task<bool> AlertaQuiebreStock(int productoId)
        {
            var producto = await _context.Productos
                .Include(p => p.Proveedor)
                .FirstOrDefaultAsync(p => p.Id == productoId);

            if (producto == null) return false;

            var mesActual = DateTime.UtcNow.Month;
            var demandaPredicha = await PredecirDemanda(productoId, mesActual);

            if (demandaPredicha < 0) return false; // datos insuficientes

            // RN21: alerta si stock actual < demanda predicha durante el lead time
            var diasLeadTime = producto.Proveedor.LeadTimeDias;
            var demandaDuranteLeadTime = demandaPredicha / 30f * diasLeadTime;

            return producto.StockActual < demandaDuranteLeadTime;
        }
    }
}
