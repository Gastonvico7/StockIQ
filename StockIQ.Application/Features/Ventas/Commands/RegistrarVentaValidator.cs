using FluentValidation;

namespace StockIQ.Application.Features.Ventas.Commands
{
    public class RegistrarVentaValidator : AbstractValidator<RegistrarVentaCommand>
    {
        public RegistrarVentaValidator()
        {
            RuleFor(x => x.UsuarioVendedor)
                .NotEmpty().WithMessage("El usuario vendedor es obligatorio.");

            RuleFor(x => x.Detalles)
                .NotEmpty().WithMessage("La venta debe tener al menos un producto.");

            RuleForEach(x => x.Detalles).ChildRules(detalle =>
            {
                detalle.RuleFor(d => d.ProductoId)
                    .GreaterThan(0).WithMessage("Debe seleccionar un producto válido.");

                detalle.RuleFor(d => d.Cantidad)
                    .GreaterThan(0).WithMessage("La cantidad debe ser mayor a cero.");
            });
        }
    }
}