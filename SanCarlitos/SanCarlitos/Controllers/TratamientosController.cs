
using Microsoft.AspNetCore.Mvc;
using SanCarlitos.Dtos;
using SanCarlitos.Dtos.Tratamiento;
using SanCarlitos.Services.Interfaces;

namespace SanCarlitos.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TratamientosController : ControllerBase
    {
        private readonly ITratamientoService _service;

        public TratamientosController(ITratamientoService service)
        {
            _service = service;
        }

        // GET: api/Tratamientos
        [HttpGet]
        public async Task<IActionResult> ObtenerTodas()
        {
            try
            {
                var tratamientos = await _service.ObtenerTodasAsync();
                return Ok(tratamientos);
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    mensaje = "Error al obtener los tratamientos."
                });
            }
        }

        // GET: api/Tratamientos/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            try
            {
                var tratamiento = await _service.ObtenerPorIdAsync(id);

                if (tratamiento == null)
                    return NotFound("Tratamiento no encontrado.");

                return Ok(tratamiento);
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    mensaje = "Error al obtener el tratamiento."
                });
            }
        }

        // GET: api/Tratamientos/consulta/5
        [HttpGet("consulta/{consultaId:int}")]
        public async Task<IActionResult> ObtenerPorConsulta(int consultaId)
        {
            try
            {
                var tratamientos =
                    await _service.ObtenerPorConsultaAsync(consultaId);

                return Ok(tratamientos);
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    mensaje = "Error al obtener los tratamientos de la consulta."
                });
            }
        }

        // POST: api/Tratamientos
        [HttpPost]
        public async Task<IActionResult> Crear(
            [FromBody] CrearTratamientoDto dto)
        {
            try
            {
                var resultado = await _service.CrearAsync(dto);

                if (!resultado.Exito)
                {
                    if (resultado.Mensaje.Contains("no existe"))
                    {
                        return NotFound(new
                        {
                            mensaje = resultado.Mensaje
                        });
                    }

                    return BadRequest(new
                    {
                        mensaje = resultado.Mensaje
                    });
                }

                return Ok(new
                {
                    mensaje = resultado.Mensaje
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    mensaje = "Error al crear el tratamiento."
                });
            }
        }

        // PUT: api/Tratamientos/5
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Actualizar(
            int id,
            [FromBody] ActualizarTratamientoDto dto)
        {
            try
            {
                var resultado = await _service.ActualizarAsync(id, dto);

                if (!resultado.Exito)
                {
                    if (resultado.Mensaje == "Tratamiento no encontrado.")
                        return NotFound(new
                        {
                            mensaje = resultado.Mensaje
                        });

                    if (resultado.Mensaje.Contains("no existe"))
                        return NotFound(new
                        {
                            mensaje = resultado.Mensaje
                        });

                    return BadRequest(new
                    {
                        mensaje = resultado.Mensaje
                    });
                }

                return Ok(new
                {
                    mensaje = resultado.Mensaje
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    mensaje = "Error al actualizar el tratamiento."
                });
            }
        }

        // DELETE: api/Tratamientos/5
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Eliminar(int id)
        {
            try
            {
                var resultado = await _service.EliminarAsync(id);

                if (!resultado.Exito)
                {
                    if (resultado.Mensaje == "Tratamiento no encontrado.")
                        return NotFound(new
                        {
                            mensaje = resultado.Mensaje
                        });

                    return BadRequest(new
                    {
                        mensaje = resultado.Mensaje
                    });
                }

                return Ok(new
                {
                    mensaje = resultado.Mensaje
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    mensaje = "Error al eliminar el tratamiento."
                });
            }
        }

        // ==========================================
        // PAGINACION CON FILTROS Y ORDENAMIENTO
        // GET: api/Tratamientos/paginado
        // ==========================================
        [HttpGet("paginado")]
        public async Task<IActionResult> ObtenerPaginado(
            [FromQuery] TratamientoQueryDto query)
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
                return StatusCode(500, new
                {
                    mensaje = "Error al obtener los tratamientos paginados."
                });
            }
        }
    }
}
