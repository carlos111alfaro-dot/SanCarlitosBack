using SanCarlitos.Dtos.Paginacion;

namespace SanCarlitos.Dtos.Consulta
{
    public class ConsultaQueryDto : PaginacionQueryDto
    {
        public int? MascotaId { get; set; }
        public int? VeterinarioId { get; set; }

        public DateTime? FechaDesde { get; set; }
        public DateTime? FechaHasta { get; set; }

        public string? Motivo { get; set; }
        public string? Diagnostico { get; set; }

        public string OrdenarPor { get; set; } = "Id";
        public bool Descendente { get; set; } = false;
    }
}
