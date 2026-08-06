using MediatR;

namespace StockIQ.Application.Features.Prediccion.Queries
{
    public class GetPrediccionQuery : IRequest<PrediccionDto>
    {
        public int ProductoId { get; set; }
        public int Mes { get; set; }
    }

    public class PrediccionDto
    {
        public int ProductoId { get; set; }
        public string ProductoNombre { get; set; } = string.Empty;
        public int Mes { get; set; }
        public float DemandaPredicha { get; set; }
        public bool AlertaQuiebre { get; set; }
        public int StockActual { get; set; }
        public bool DatosInsuficientes { get; set; }
    }
}
