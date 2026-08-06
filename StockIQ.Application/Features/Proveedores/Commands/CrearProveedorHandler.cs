using MediatR;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Entities;

namespace StockIQ.Application.Features.Proveedores.Commands
{
    public class CrearProveedorHandler : IRequestHandler<CrearProveedorCommand, int>
    {
        private readonly IStockIQDbContext _context;

        public CrearProveedorHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<int> Handle(CrearProveedorCommand request, CancellationToken cancellationToken)
        {
            var proveedor = new Proveedor
            {
                Nombre = request.Nombre,
                Telefono = request.Telefono,
                Email = request.Email,
                LeadTimeDias = request.LeadTimeDias
            };

            _context.Proveedores.Add(proveedor);
            await _context.SaveChangesAsync(cancellationToken);

            return proveedor.Id;
        }
    }
}
