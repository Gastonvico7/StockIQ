using MediatR;

namespace StockIQ.Application.Features.Movimientos.Queries
{
    public class GetMovimientosQuery : IRequest<List<MovimientoDto>>
    {
        public int? ProductoId { get; set; } // filtro opcional por producto
    }

    public class MovimientoDto
    {
        public int Id { get; set; }
        public string ProductoNombre { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public string? Motivo { get; set; }
        public string UsuarioResponsable { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; }
    }
}
