using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StockIQ.Application.Interfaces;
using StockIQ.Domain.Entities;
using StockIQ.Domain.Enums;
using System.Globalization;
using System.Security.Claims;

namespace StockIQ.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ImportacionProductosController : ControllerBase
    {
        private const int MaxFilas = 2000;
        private const long MaxBytes = 5_000_000;

        private readonly IStockIQDbContext _context;

        public ImportacionProductosController(IStockIQDbContext context)
        {
            _context = context;
        }

        // ---------- Descargar la plantilla ----------
        [HttpGet("plantilla")]
        public async Task<IActionResult> Plantilla()
        {
            var categorias = await _context.Categorias
                .OrderBy(c => c.Nombre)
                .Select(c => c.Nombre)
                .ToListAsync();

            using var wb = new XLWorkbook();

            var ws = wb.Worksheets.Add("Productos");
            string[] cabecera = { "Código", "Nombre", "Descripción", "Categoría", "Precio", "Stock inicial", "Stock mínimo" };
            for (var i = 0; i < cabecera.Length; i++)
                ws.Cell(1, i + 1).Value = cabecera[i];

            var rango = ws.Range(1, 1, 1, cabecera.Length);
            rango.Style.Font.Bold = true;
            rango.Style.Font.FontColor = XLColor.White;
            rango.Style.Fill.BackgroundColor = XLColor.FromHtml("#0B1B33");

            ws.Column(1).Width = 16;
            ws.Column(2).Width = 38;
            ws.Column(3).Width = 38;
            ws.Column(4).Width = 22;
            ws.Column(5).Width = 14;
            ws.Column(6).Width = 14;
            ws.Column(7).Width = 14;
            ws.SheetView.FreezeRows(1);

            var hojaCat = wb.Worksheets.Add("Categorías válidas");
            hojaCat.Cell(1, 1).Value = "Categorías que existen en StockIQ";
            hojaCat.Cell(1, 1).Style.Font.Bold = true;
            for (var i = 0; i < categorias.Count; i++)
                hojaCat.Cell(i + 2, 1).Value = categorias[i];
            hojaCat.Column(1).Width = 40;

            var ayuda = wb.Worksheets.Add("Instrucciones");
            var lineas = new[]
            {
                "CÓMO COMPLETAR LA PLANTILLA",
                "",
                "1. Completá una fila por producto en la hoja 'Productos' (no borres ni cambies la fila de títulos).",
                "2. Obligatorios: Código, Nombre, Categoría y Precio.",
                "3. Categoría: tiene que ser una de la hoja 'Categorías válidas' (escrita igual).",
                "4. Precio: número mayor a 0. Ejemplo: 25000",
                "5. Stock inicial: cantidad que hay hoy. Si lo dejás vacío se toma 0.",
                "6. Stock mínimo: cuando el stock llega a este número, el producto figura como crítico. Si lo dejás vacío se toma 5.",
                "7. Descripción es opcional.",
                "8. Si un código ya existe en el sistema, esa fila se omite (no se pisa el producto).",
                "9. Máximo 2000 productos por archivo. Guardalo como .xlsx.",
                "",
                "Ejemplo de fila: EJ-001 | Auriculares Bluetooth | Con estuche | Accesorios | 25000 | 10 | 3"
            };
            for (var i = 0; i < lineas.Length; i++)
                ayuda.Cell(i + 1, 1).Value = lineas[i];
            ayuda.Cell(1, 1).Style.Font.Bold = true;
            ayuda.Column(1).Width = 120;

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return File(ms.ToArray(),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "StockIQ_Plantilla_Productos.xlsx");
        }

        // ---------- Importar el Excel completado ----------
        [HttpPost]
        public async Task<IActionResult> Importar(IFormFile archivo)
        {
            if (archivo == null || archivo.Length == 0)
                return BadRequest("Elegí un archivo Excel para importar.");

            if (!archivo.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                return BadRequest("El archivo tiene que ser un Excel (.xlsx).");

            if (archivo.Length > MaxBytes)
                return BadRequest("El archivo es demasiado grande (máximo 5 MB).");

            XLWorkbook wb;
            try
            {
                using var stream = archivo.OpenReadStream();
                wb = new XLWorkbook(stream);
            }
            catch
            {
                return BadRequest("No se pudo leer el archivo. Verificá que sea un Excel (.xlsx) válido.");
            }

            using (wb)
            {
                var ws = wb.Worksheets.FirstOrDefault(w => w.Name.Equals("Productos", StringComparison.OrdinalIgnoreCase))
                         ?? wb.Worksheet(1);

                var ultima = ws.LastRowUsed()?.RowNumber() ?? 1;
                if (ultima - 1 > MaxFilas)
                    return BadRequest($"El archivo tiene más de {MaxFilas} filas. Dividilo en partes.");

                // Datos del sistema para validar
                var categorias = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var c in await _context.Categorias.ToListAsync())
                    categorias.TryAdd(c.Nombre.Trim(), c.Id);

                var existentes = (await _context.Productos.Select(p => p.Codigo).ToListAsync())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var sinProveedor = await _context.Proveedores
                    .FirstOrDefaultAsync(p => p.Nombre == "Sin proveedor");
                if (sinProveedor == null)
                {
                    sinProveedor = new Proveedor { Nombre = "Sin proveedor" };
                    _context.Proveedores.Add(sinProveedor);
                    await _context.SaveChangesAsync(CancellationToken.None);
                }

                var usuario = User.FindFirst(ClaimTypes.Email)?.Value
                              ?? User.FindFirst("email")?.Value
                              ?? User.Identity?.Name
                              ?? "importación";

                var enArchivo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var errores = new List<object>();
                var creados = 0;
                var yaExistian = 0;

                for (var r = 2; r <= ultima; r++)
                {
                    var codigo = Texto(ws.Cell(r, 1));
                    var nombre = Texto(ws.Cell(r, 2));
                    var descripcion = Texto(ws.Cell(r, 3));
                    var categoriaNombre = Texto(ws.Cell(r, 4));

                    // Fila vacía: se ignora
                    if (codigo == "" && nombre == "" && descripcion == "" && categoriaNombre == ""
                        && ws.Cell(r, 5).IsEmpty() && ws.Cell(r, 6).IsEmpty() && ws.Cell(r, 7).IsEmpty())
                        continue;

                    var problemas = new List<string>();

                    if (codigo == "") problemas.Add("Falta el código.");
                    if (nombre == "") problemas.Add("Falta el nombre.");

                    int categoriaId = 0;
                    if (categoriaNombre == "")
                        problemas.Add("Falta la categoría.");
                    else if (!categorias.TryGetValue(categoriaNombre, out categoriaId))
                        problemas.Add($"La categoría '{categoriaNombre}' no existe (revisá la hoja 'Categorías válidas').");

                    if (!TryNumero(ws.Cell(r, 5), out var precio) || precio <= 0)
                        problemas.Add("El precio tiene que ser un número mayor a 0.");

                    var stock = 0m;
                    if (!ws.Cell(r, 6).IsEmpty() && (!TryNumero(ws.Cell(r, 6), out stock) || stock < 0 || stock != Math.Floor(stock)))
                        problemas.Add("El stock inicial tiene que ser un número entero, 0 o mayor.");

                    var minimo = 5m;
                    if (!ws.Cell(r, 7).IsEmpty() && (!TryNumero(ws.Cell(r, 7), out minimo) || minimo < 0 || minimo != Math.Floor(minimo)))
                        problemas.Add("El stock mínimo tiene que ser un número entero, 0 o mayor.");

                    if (codigo != "" && enArchivo.Contains(codigo))
                        problemas.Add("El código está repetido en el archivo.");

                    if (problemas.Count > 0)
                    {
                        errores.Add(new { fila = r, codigo, mensaje = string.Join(" ", problemas) });
                        continue;
                    }

                    enArchivo.Add(codigo);

                    // Código que ya existe en el sistema: se omite
                    if (existentes.Contains(codigo))
                    {
                        yaExistian++;
                        continue;
                    }

                    var stockInt = (int)stock;
                    var minimoInt = (int)minimo;

                    var producto = new Producto
                    {
                        Codigo = codigo,
                        Nombre = nombre,
                        Descripcion = descripcion == "" ? null : descripcion,
                        Precio = precio,
                        StockActual = stockInt,
                        StockMinimo = minimoInt,
                        StockMaximo = minimoInt >= 100 ? minimoInt + 100 : 100,
                        CategoriaId = categoriaId,
                        ProveedorId = sinProveedor.Id
                    };

                    // El stock inicial queda registrado en el historial
                    if (stockInt > 0)
                    {
                        producto.Movimientos.Add(new Movimiento
                        {
                            Tipo = TipoMovimiento.Ingreso,
                            Cantidad = stockInt,
                            Motivo = "Stock inicial (importación)",
                            UsuarioResponsable = usuario
                        });
                    }

                    _context.Productos.Add(producto);
                    creados++;
                }

                try
                {
                    await _context.SaveChangesAsync(CancellationToken.None);
                }
                catch (Exception ex)
                {
                    return BadRequest("No se pudo guardar la importación: " + (ex.InnerException?.Message ?? ex.Message));
                }

                return Ok(new { creados, yaExistian, errores });
            }
        }

        private static string Texto(IXLCell c) => c.IsEmpty() ? "" : c.GetString().Trim();

        // Acepta números de Excel y también texto como "1.500,50" o "$ 25000"
        private static bool TryNumero(IXLCell c, out decimal valor)
        {
            valor = 0;
            if (c.IsEmpty()) return false;

            if (c.DataType == XLDataType.Number)
            {
                valor = (decimal)c.GetDouble();
                return true;
            }

            var t = c.GetString().Trim().Replace("$", "").Replace(" ", "");
            return decimal.TryParse(t, NumberStyles.Number, new CultureInfo("es-AR"), out valor)
                   || decimal.TryParse(t, NumberStyles.Number, CultureInfo.InvariantCulture, out valor);
        }
    }
}