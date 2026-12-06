
using System.ComponentModel.DataAnnotations;

namespace SanCarlitos.Dtos.Autenticacion
{
    public sealed class SolicitarRecuperacionDto
    {
        [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
        [StringLength(100)]
        public string NombreUsuario { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo no es válido.")]
        [StringLength(256)]
        public string Correo { get; set; } = string.Empty;
    }
}
