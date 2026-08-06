using MediatR;

namespace StockIQ.Application.Features.Pedidos.Commands
{
    public class ConfirmarRecepcionCommand : IRequest<bool>
    {
        public int PedidoId { get; set; }
        public string UsuarioResponsable { get; set; } = string.Empty;
        public List<RecepcionDetalleDto> Detalles { get; set; } = new();
    }

    public class RecepcionDetalleDto
    {
        public int ProductoId { get; set; }
        public int CantidadRecibida { get; set; }
    }
}
