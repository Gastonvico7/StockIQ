using StockIQ.Application.Features.Prediccion.Queries;

namespace StockIQ.Application.Interfaces
{
    public interface IPrediccionService
    {
        Task<float> PredecirDemanda(int productoId, int mes);
        Task<bool> AlertaQuiebreStock(int productoId);

        // Predicción de todos los productos activos en una sola pasada.
        // forzar = true ignora lo guardado en memoria y vuelve a calcular.
        Task<List<PrediccionDto>> PredecirTodos(int mes, bool forzar = false);
    }
}