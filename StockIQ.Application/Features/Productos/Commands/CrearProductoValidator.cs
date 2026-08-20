using FluentValidation;

namespace StockIQ.Application.Features.Productos.Commands
{
    public class CrearProductoValidator : AbstractValidator<CrearProductoCommand>
    {
        public CrearProductoValidator()
        {
            RuleFor(x => x.Codigo)
                .NotEmpty().WithMessage("El código es obligatorio.")
                .MaximumLength(50).WithMessage("El código no puede superar 50 caracteres.");

            RuleFor(x => x.Nombre)
                .NotEmpty().WithMessage("El nombre es obligatorio.")
                .MaximumLength(200).WithMessage("El nombre no puede superar 200 caracteres.");

            RuleFor(x => x.Precio)
                .GreaterThan(0).WithMessage("El precio debe ser mayor a cero.");

            RuleFor(x => x.StockMinimo)
                .GreaterThanOrEqualTo(0).WithMessage("El stock mínimo no puede ser negativo.");

            RuleFor(x => x.StockMaximo)
                .GreaterThan(x => x.StockMinimo)
                .WithMessage("El stock máximo debe ser mayor al stock mínimo.");

            RuleFor(x => x.CategoriaId)
                .GreaterThan(0).WithMessage("Debe seleccionar una categoría.");

            RuleFor(x => x.ProveedorId)
                .GreaterThan(0).WithMessage("Debe seleccionar un proveedor.");
        }
    }
}
