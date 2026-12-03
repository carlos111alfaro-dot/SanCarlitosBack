using SanCarlitos.Dtos.Paginacion;

namespace SanCarlitos.Dtos.Consulta
{
    public class ConsultaQueryDto : PaginacionQueryDto
    {
        public string? MascotaNombre { get; set; }

        public string? VeterinarioNombre { get; set; }

        public string OrdenarPor { get; set; } = "Id";

        public bool Descendente { get; set; } = false;
    }
}
