using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using tienda.Application.DTOs.Usuario;
using tienda.Application.Interface.Service;
using tienda.Application.Response;
using System.Security.Claims;

namespace tienda.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsuarioController : ControllerBase
    {
        private readonly IUsuarioService _service;

        public UsuarioController(IUsuarioService service)
        {
            _service = service;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<
            RespuestaPaginada<UsuarioDto>>>
            ObtenerTodos(
                [FromQuery] int pagina = 1,
                [FromQuery] int tamanio = 10)
        {
            var registros = await _service
                .ObtenerTodosAsync(pagina, tamanio);

            var total = await _service
                .ContarAsync();

            var respuesta =
                new RespuestaPaginada<UsuarioDto>(
                    registros,
                    total,
                    pagina,
                    tamanio);

            return Ok(respuesta);
        }

        [HttpGet("{id}", Name = "ObtenerUsuario")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UsuarioDto>>
            ObtenerUsuario(string id)
        {
            var registro = await _service
                .ObtenerPorIdAsync(id);

            if (registro == null)
                return NotFound(
                    "Usuario no encontrado.");

            return Ok(registro);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UsuarioDto>> Crear(
            [FromBody] UsuarioCrearDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var usuario = await _service.CrearAsync(dto);

            return CreatedAtRoute(
                "ObtenerUsuario",
                new { id = usuario.Id },
                usuario);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UsuarioDto>> Actualizar(
            string id,
            [FromBody] UsuarioEditarDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            return Ok(await _service.ActualizarAsync(id, dto));
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> Eliminar(string id)
        {
            var usuarioActualId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (id == usuarioActualId)
                return BadRequest(
                    "No puedes eliminar tu propia cuenta mientras tienes la sesión iniciada.");

            await _service.EliminarAsync(id);
            return NoContent();
        }
    }
}
