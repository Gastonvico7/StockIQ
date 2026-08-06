using MediatR;

namespace StockIQ.Application.Features.Proveedores.Commands
{
    public class EliminarProveedorCommand : IRequest<bool>
    {
        public int Id { get; set; }
    }
}