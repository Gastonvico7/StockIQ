using MediatR;

namespace StockIQ.Application.Features.Productos.Commands
{
    public class EliminarProductoCommand : IRequest<bool>
    {
        public int Id { get; set; }
    }
}