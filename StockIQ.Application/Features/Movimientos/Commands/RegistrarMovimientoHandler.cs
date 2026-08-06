using MediatR;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Entities;
using StockIQ.Domain.Enums;

namespace StockIQ.Application.Features.Movimientos.Commands
{
    public class RegistrarMovimientoHandler : IRequestHandler<RegistrarMovimientoCommand, int>
    {
        private readonly IStockIQDbContext _context;

        public RegistrarMovimientoHandler(IStockIQDbContext context)
        {
            _context = context;
        }

        public async Task<int> Handle(RegistrarMovimientoCommand request, CancellationToken cancellationToken)
        {
            var producto = await _context.Productos
                .FirstOrDefaultAsync(p => p.Id == request.ProductoId, cancellationToken);

            if (producto == null)
                throw new Exception("Producto no encontrado.");

            // RN10: ajuste manual requiere motivo obligatorio
            if (request.Tipo == TipoMovimiento.Ajuste && string.IsNullOrWhiteSpace(request.Motivo))
                throw new Exception("El motivo es obligatorio para ajustes de stock.");

            // RN01: no puede quedar stock negativo
            if (request.Tipo == TipoMovimiento.Egreso && producto.StockActual - request.Cantidad < 0)
                throw new Exception("Stock insuficiente. No se puede registrar el egreso.");

            // Actualizar stock según tipo de movimiento
            if (request.Tipo == TipoMovimiento.Ingreso)
                producto.StockActual += request.Cantidad;
            else if (request.Tipo == TipoMovimiento.Egreso)
                producto.StockActual -= request.Cantidad;
            else if (request.Tipo == TipoMovimiento.Ajuste)
                producto.StockActual = request.Cantidad;

            producto.FechaModificacion = DateTime.UtcNow;

            // RN09: registrar el movimiento con trazabilidad completa
            var movimiento = new Movimiento
            {
                ProductoId = request.ProductoId,
                Tipo = request.Tipo,
                Cantidad = request.Cantidad,
                Motivo = request.Motivo,
                UsuarioResponsable = request.UsuarioResponsable
            };

            _context.Movimientos.Add(movimiento);
            await _context.SaveChangesAsync(cancellationToken);

            return movimiento.Id;
        }
    }
}
