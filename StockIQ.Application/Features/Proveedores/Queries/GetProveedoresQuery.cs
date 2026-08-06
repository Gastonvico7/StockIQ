using MediatR;

namespace StockIQ.Application.Features.Proveedores.Queries
{
    public class GetProveedoresQuery : IRequest<List<ProveedorDto>>
    {
    }

    public class ProveedorDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Email { get; set; }
        public int LeadTimeDias { get; set; }
        public bool Activo { get; set; }
    }
}
