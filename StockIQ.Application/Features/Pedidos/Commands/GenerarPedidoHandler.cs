using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Entities;
using StockIQ.Domain.Enums;

namespace StockIQ.Application.Features.Pedidos.Commands
{
    public class GenerarPedidoHandler : IRequestHandler<GenerarPedidoCommand, int>
    {
        private readonly IStockIQDbContext _context;

        public GenerarPedidoHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<int> Handle(GenerarPedidoCommand request, CancellationToken cancellationToken)
        {
            var proveedor = await _context.Proveedores
                .FirstOrDefaultAsync(p => p.Id == request.ProveedorId, cancellationToken);

            if (proveedor == null)
                throw new Exception("Proveedor no encontrado.");

            var pedido = new Pedido
            {
                ProveedorId = request.ProveedorId,
                Estado = EstadoPedido.Pendiente,
                Observaciones = request.Observaciones,
                UsuarioSolicitante = request.UsuarioSolicitante
            };

            foreach (var detalle in request.Detalles)
            {
                var producto = await _context.Productos
                    .FirstOrDefaultAsync(p => p.Id == detalle.ProductoId, cancellationToken);

                if (producto == null)
                    throw new Exception($"Producto {detalle.ProductoId} no encontrado.");

                pedido.Detalles.Add(new PedidoDetalle
                {
                    ProductoId = detalle.ProductoId,
                    CantidadSolicitada = detalle.CantidadSolicitada,
                    CantidadRecibida = 0
                });
            }

            _context.Pedidos.Add(pedido);
            await _context.SaveChangesAsync(cancellationToken);

            return pedido.Id;
        }
    }
}
