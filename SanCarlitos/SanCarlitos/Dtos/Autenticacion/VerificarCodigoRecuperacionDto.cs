
using System.ComponentModel.DataAnnotations;

namespace SanCarlitos.Dtos.Autenticacion
{
    public sealed class VerificarCodigoRecuperacionDto
    {
        [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
        [StringLength(100)]
        public string NombreUsuario { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo no es válido.")]
        public string Correo { get; set; } = string.Empty;

        [Required(ErrorMessage = "El código es obligatorio.")]
        [RegularExpression(
            @"^\d{6}$",
            ErrorMessage = "El código debe tener 6 dígitos.")]
        public string Codigo { get; set; } = string.Empty;
    }
}
