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

            // La cantidad no puede ser negativa; en ingresos y egresos tiene que ser mayor a 0
            if (request.Cantidad < 0)
                throw new Exception("La cantidad no puede ser negativa.");

            if (request.Tipo != TipoMovimiento.Ajuste && request.Cantidad == 0)
                throw new Exception("La cantidad debe ser mayor a 0.");

            // RN10: ajuste manual requiere motivo obligatorio
            if (request.Tipo == TipoMovimiento.Ajuste && string.IsNullOrWhiteSpace(request.Motivo))
                throw new Exception("El motivo es obligatorio para ajustes de stock.");

            // RN01: no puede quedar stock negativo
            if (request.Tipo == TipoMovimiento.Egreso && producto.StockActual - request.Cantidad < 0)
                throw new Exception("Stock insuficiente. No se puede registrar el egreso.");

            var stockAnterior = producto.StockActual;
            var motivo = request.Motivo?.Trim();

            // Actualizar stock según tipo de movimiento
            if (request.Tipo == TipoMovimiento.Ingreso)
            {
                producto.StockActual += request.Cantidad;
            }
            else if (request.Tipo == TipoMovimiento.Egreso)
            {
                producto.StockActual -= request.Cantidad;
            }
            else if (request.Tipo == TipoMovimiento.Ajuste)
            {
                producto.StockActual = request.Cantidad;
                // En un ajuste, la cantidad es el stock final: se deja anotado de cuánto a cuánto cambió
                motivo = $"{motivo} (stock {stockAnterior} → {request.Cantidad})";
            }

            producto.FechaModificacion = DateTime.UtcNow;

            // RN09: registrar el movimiento con trazabilidad completa
            var movimiento = new Movimiento
            {
                ProductoId = request.ProductoId,
                Tipo = request.Tipo,
                Cantidad = request.Cantidad,
                Motivo = motivo,
                UsuarioResponsable = request.UsuarioResponsable
            };

            _context.Movimientos.Add(movimiento);
            await _context.SaveChangesAsync(cancellationToken);

            return movimiento.Id;
        }
    }
}