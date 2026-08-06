using MediatR;

namespace StockIQ.Application.Features.Proveedores.Commands
{
    public class ActualizarProveedorCommand : IRequest<bool>
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public int LeadTimeDias { get; set; }
    }
}