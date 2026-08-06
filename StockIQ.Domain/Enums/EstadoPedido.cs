using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StockIQ.Domain.Enums
{
    public enum EstadoPedido
    {
        Pendiente = 1,
        RecibidoParcial = 2,
        RecibidoCompleto = 3,
        Cancelado = 4
    }
}
