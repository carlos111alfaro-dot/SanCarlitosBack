using SanCarlitos.Dtos.Paginacion;

namespace SanCarlitos.Dtos.Reportes
{
    public class ReporteQueryDto : PaginacionQueryDto
    {
        public DateTime? FechaDesde { get; set; }
        public DateTime? FechaHasta { get; set; }

        public int? MascotaId { get; set; }
        public int? VeterinarioId { get; set; }

        public string? TipoReporte { get; set; }

        public string OrdenarPor { get; set; } = "Id";
        public bool Descendente { get; set; } = false;
    }
}
