using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;

namespace StockIQ.Application.Features.Prediccion.Queries
{
    public class GetPrediccionHandler : IRequestHandler<GetPrediccionQuery, PrediccionDto>
    {
        private readonly IStockIQDbContext _context;
        private readonly IPrediccionService _prediccionService;

        public GetPrediccionHandler(IStockIQDbContext context, IPrediccionService prediccionService)
        {
            _context = context;
            _prediccionService = prediccionService;
        }

        public async Task<PrediccionDto> Handle(GetPrediccionQuery request, CancellationToken cancellationToken)
        {
            var producto = await _context.Productos
                .FirstOrDefaultAsync(p => p.Id == request.ProductoId, cancellationToken);

            if (producto == null)
                throw new Exception("Producto no encontrado.");

            var demanda = await _prediccionService.PredecirDemanda(request.ProductoId, request.Mes);
            var alerta = await _prediccionService.AlertaQuiebreStock(request.ProductoId);

            return new PrediccionDto
            {
                ProductoId = producto.Id,
                ProductoNombre = producto.Nombre,
                Mes = request.Mes,
                DemandaPredicha = demanda,
                AlertaQuiebre = alerta,
                StockActual = producto.StockActual,
                DatosInsuficientes = demanda < 0
            };
        }
    }
}