
using System.ComponentModel.DataAnnotations;

namespace SanCarlitos.Dtos.Autenticacion
{
    public sealed class RestablecerContrasenaDto
    {
        [Required]
        [StringLength(100)]
        public string NombreUsuario { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Correo { get; set; } = string.Empty;

        [Required]
        public string TokenRecuperacion { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        public string NuevaContrasena { get; set; } = string.Empty;

        [Required]
        [Compare(nameof(NuevaContrasena),
            ErrorMessage = "Las contraseñas no coinciden.")]
        public string ConfirmarContrasena { get; set; } = string.Empty;
    }
}
