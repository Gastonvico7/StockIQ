namespace StockIQ.Application.Interfaces
{
    public interface IPrediccionService
    {
        Task<float> PredecirDemanda(int productoId, int mes);
        Task<bool> AlertaQuiebreStock(int productoId);
    }
}
