
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SanCarlitos.Dtos.Autenticacion;
using SanCarlitos.Services.Autenticacion;

namespace SanCarlitos.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public sealed class AutenticacionController : ControllerBase
    {
        private readonly IAutenticacionService _autenticacionService;

        public AutenticacionController(
            IAutenticacionService autenticacionService)
        {
            _autenticacionService = autenticacionService;
        }

        [AllowAnonymous]
        [HttpPost("login")]
        [ProducesResponseType(typeof(TokenDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<TokenDto>> Login(
            [FromBody] LoginDto dto)
        {
            var token = await _autenticacionService.LoginAsync(dto);

            if (token is null)
            {
                return Unauthorized(new
                {
                    mensaje = "Usuario o contraseña incorrectos."
                });
            }

            return Ok(token);
        }

        [AllowAnonymous]
        [HttpPost("solicitar-recuperacion")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> SolicitarRecuperacion(
            [FromBody] SolicitarRecuperacionDto dto)
        {
            try
            {
                await _autenticacionService.SolicitarRecuperacionAsync(dto);

                return Ok(new
                {
                    mensaje = "Si los datos corresponden a una cuenta válida, recibirás instrucciones de recuperación en tu correo."
                });
            }
            catch (Exception)
            {
                return Ok(new
                {
                    mensaje = "No se pudo completar el envío en este momento. Intenta nuevamente más tarde."
                });
            }
        }

        [AllowAnonymous]
        [HttpPost("verificar-codigo")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> VerificarCodigo(
            [FromBody] VerificarCodigoRecuperacionDto dto)
        {
            try
            {
                var tokenRecuperacion =
                    await _autenticacionService.VerificarCodigoAsync(dto);

                if (string.IsNullOrWhiteSpace(tokenRecuperacion))
                {
                    return BadRequest(new
                    {
                        mensaje = "El código es incorrecto, ha expirado o ya no es válido."
                    });
                }

                return Ok(new
                {
                    mensaje = "Código verificado correctamente.",
                    tokenRecuperacion
                });
            }
            catch (Exception)
            {
                return BadRequest(new
                {
                    mensaje = "No se pudo verificar el código. Comprueba los datos e inténtalo nuevamente."
                });
            }
        }

        [AllowAnonymous]
        [HttpPost("restablecer-contrasena")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> RestablecerContrasena(
            [FromBody] RestablecerContrasenaDto dto)
        {
            try
            {
                var resultado =
                    await _autenticacionService.RestablecerContrasenaAsync(dto);

                if (!resultado)
                {
                    return BadRequest(new
                    {
                        mensaje = "No se pudo restablecer la contraseña. El token puede ser inválido, haber expirado o ya haber sido utilizado."
                    });
                }

                return Ok(new
                {
                    mensaje = "La contraseña se restableció correctamente."
                });
            }
            catch (Exception)
            {
                return BadRequest(new
                {
                    mensaje = "No se pudo restablecer la contraseña. Verifica los datos e inténtalo nuevamente."
                });
            }
        }
    }
}
