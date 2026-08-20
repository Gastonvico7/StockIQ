using FluentValidation;

namespace StockIQ.Application.Features.Movimientos.Commands
{
    public class RegistrarMovimientoValidator : AbstractValidator<RegistrarMovimientoCommand>
    {
        public RegistrarMovimientoValidator()
        {
            RuleFor(x => x.ProductoId)
                .GreaterThan(0).WithMessage("Debe seleccionar un producto válido.");

            RuleFor(x => x.Cantidad)
                .GreaterThan(0).WithMessage("La cantidad debe ser mayor a cero.");

            RuleFor(x => x.UsuarioResponsable)
                .NotEmpty().WithMessage("El usuario responsable es obligatorio.");

            RuleFor(x => x.Motivo)
                .NotEmpty().WithMessage("El motivo es obligatorio para ajustes de stock.")
                .When(x => x.Tipo == Domain.Enums.TipoMovimiento.Ajuste);
        }
    }
}