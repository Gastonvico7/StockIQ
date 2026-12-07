using MediatR;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Prediccion.Queries
{
    public class GetPrediccionesHandler : IRequestHandler<GetPrediccionesQuery, List<PrediccionDto>>
    {
        private readonly IPrediccionService _prediccionService;

        public GetPrediccionesHandler(IPrediccionService prediccionService)
        {
            _prediccionService = prediccionService;
        }

        public Task<List<PrediccionDto>> Handle(GetPrediccionesQuery request, CancellationToken cancellationToken)
        {
            return _prediccionService.PredecirTodos(request.Mes, request.Forzar);
        }
    }
}