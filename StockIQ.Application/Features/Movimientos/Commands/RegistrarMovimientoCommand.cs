using MediatR;
using StockIQ.Domain.Enums;

namespace StockIQ.Application.Features.Movimientos.Commands
{
    public class RegistrarMovimientoCommand : IRequest<int>
    {
        public int ProductoId { get; set; }
        public TipoMovimiento Tipo { get; set; }
        public int Cantidad { get; set; }
        public string? Motivo { get; set; }
        public string UsuarioResponsable { get; set; } = string.Empty;
    }
}
