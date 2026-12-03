
using SanCarlitos.Dtos.Paginacion;

namespace SanCarlitos.Dtos.Usuario
{
    public class UsuarioQueryDto : PaginacionQueryDto
    {
        public string? Busqueda { get; set; }

        public string? NombreUsuario { get; set; }
        public string? Correo { get; set; }
        public string? Rol { get; set; }
        public bool? Activo { get; set; }

        public string OrdenarPor { get; set; } = "Id";
        public bool Descendente { get; set; } = false;
    }
}
