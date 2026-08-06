using MediatR;

namespace StockIQ.Application.Features.Ventas.Commands
{
    public class AnularVentaCommand : IRequest<bool>
    {
        public int Id { get; set; }
        public string UsuarioResponsable { get; set; } = string.Empty;
    }
}
