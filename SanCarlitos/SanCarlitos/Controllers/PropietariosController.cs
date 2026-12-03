using Microsoft.AspNetCore.Mvc;
using SanCarlitos.Dtos.Propietario;
using SanCarlitos.Services.Interfaces;

namespace SanCarlitos.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PropietariosController : ControllerBase
    {
        private readonly IPropietarioService _service;

        public PropietariosController(
            IPropietarioService service)
        {
            _service = service;
        }

        // LISTAR TODOS LOS PROPIETARIOS
        [HttpGet]
        public async Task<IActionResult> ObtenerTodos()
        {
            try
            {
                var propietarios =
                    await _service.ObtenerTodosAsync();

                return Ok(propietarios);
            }
            catch (Exception)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        mensaje = "Error al obtener los propietarios."
                    });
            }
        }

        // OBTENER PROPIETARIO POR ID
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            try
            {
                var propietario =
                    await _service.ObtenerPorIdAsync(id);

                if (propietario == null)
                {
                    return NotFound(new
                    {
                        mensaje = "Propietario no encontrado."
                    });
                }

                return Ok(propietario);
            }
            catch (Exception)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        mensaje = "Error al obtener el propietario."
                    });
            }
        }

        // REGISTRAR PROPIETARIO
        [HttpPost]
        public async Task<IActionResult> Crear(
            [FromBody] CrearPropietarioDto dto)
        {
            try
            {
                var propietario =
                    await _service.CrearAsync(dto);

                return CreatedAtAction(
                    nameof(ObtenerPorId),
                    new { id = propietario.Id },
                    propietario);
            }
            catch (Exception)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        mensaje = "Error al registrar el propietario."
                    });
            }
        }

        // ACTUALIZAR PROPIETARIO
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Actualizar(
            int id,
            [FromBody] ActualizarPropietarioDto dto)
        {
            try
            {
                var actualizado =
                    await _service.ActualizarAsync(id, dto);

                if (!actualizado)
                {
                    return NotFound(new
                    {
                        mensaje = "Propietario no encontrado."
                    });
                }

                return Ok(new
                {
                    mensaje = "Propietario actualizado correctamente."
                });
            }
            catch (Exception)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        mensaje = "Error al actualizar el propietario."
                    });
            }
        }

        // ELIMINAR PROPIETARIO
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Eliminar(int id)
        {
            try
            {
                var eliminado =
                    await _service.EliminarAsync(id);

                if (!eliminado)
                {
                    return NotFound(new
                    {
                        mensaje = "Propietario no encontrado."
                    });
                }

                return Ok(new
                {
                    mensaje = "Propietario eliminado correctamente."
                });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new
                {
                    mensaje = ex.Message
                });
            }
            catch (Exception)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        mensaje = "Error al eliminar el propietario."
                    });
            }
        }

        // LISTAR PROPIETARIOS CON PAGINACIÓN Y BÚSQUEDA
        [HttpGet("paginado")]
        public async Task<IActionResult> ObtenerPaginado(
            [FromQuery] PropietarioQueryDto query)
        {
            try
            {
                var resultado =
                    await _service.ObtenerPaginadoAsync(query);

                return Ok(resultado);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    mensaje = ex.Message
                });
            }
            catch (Exception)
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        mensaje = "Error al obtener los propietarios paginados."
                    });
            }
        }
    }
}