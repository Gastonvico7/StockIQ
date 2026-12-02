using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockIQ.API.Services;

namespace StockIQ.API.Controllers
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/[controller]")]
    public class DemoController : ControllerBase
    {
        private readonly DemoDataService _demo;

        public DemoController(DemoDataService demo)
        {
            _demo = demo;
        }

        [HttpGet("estado")]
        public async Task<IActionResult> Estado() =>
            Ok(new { ventasDemo = await _demo.Contar() });

        [HttpPost("cargar")]
        public async Task<IActionResult> Cargar([FromQuery] bool ajustarStock = true, CancellationToken ct = default) =>
            Ok(await _demo.Cargar(ajustarStock, ct));

        [HttpDelete("borrar")]
        public async Task<IActionResult> Borrar(CancellationToken ct = default) =>
            Ok(new { eliminadas = await _demo.Borrar(ct) });
    }
}