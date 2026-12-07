using MediatR;

namespace StockIQ.Application.Features.Prediccion.Queries
{
    public class GetPrediccionesQuery : IRequest<List<PrediccionDto>>
    {
        public int Mes { get; set; }
        public bool Forzar { get; set; }
    }
}