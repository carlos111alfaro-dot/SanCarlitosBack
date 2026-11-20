
using Microsoft.EntityFrameworkCore;
using SanCarlitos.Dtos;
using SanCarlitos.Dtos.Paginacion;
using SanCarlitos.Dtos.Tratamiento;
using SanCarlitos.Models;
using SanCarlitos.Repositories.Interfaces;
using SanCarlitos.Services.Interfaces;
using System.Linq.Expressions;

namespace SanCarlitos.Services
{
    public class TratamientoService : ITratamientoService
    {
        private readonly ITratamientoRepository _repository;

        public TratamientoService(ITratamientoRepository repository)
        {
            _repository = repository;
        }

        // CONVERTIR A DTO
        private static TratamientoDto ConvertirDto(Tratamiento t)
        {
            return new TratamientoDto
            {
                Id = t.Id,
                ConsultaId = t.ConsultaId,
                ConsultaMotivo = t.Consulta?.Motivo,
                Descripcion = t.Descripcion,
                Medicamento = t.Medicamento ?? string.Empty,
                Dosis = t.Dosis ?? string.Empty,
                DuracionDias = t.DuracionDias,
                Costo = t.Costo
            };
        }

        // OBTENER TODOS
        public async Task<List<TratamientoDto>> ObtenerTodasAsync()
        {
            var tratamientos =
                await _repository.ObtenerTodosConConsultaAsync();

            return tratamientos.Select(ConvertirDto).ToList();
        }

        // OBTENER POR ID
        public async Task<TratamientoDto?> ObtenerPorIdAsync(int id)
        {
            var tratamiento =
                await _repository.ObtenerConConsultaPorIdAsync(id);

            if (tratamiento == null)
                return null;

            return ConvertirDto(tratamiento);
        }

        // OBTENER POR CONSULTA
        public async Task<List<TratamientoDto>> ObtenerPorConsultaAsync(
            int consultaId)
        {
            var tratamientos =
                await _repository.ObtenerPorConsultaAsync(consultaId);

            return tratamientos.Select(ConvertirDto).ToList();
        }

        // CREAR
        public async Task<(bool Exito, string Mensaje)> CrearAsync(
            CrearTratamientoDto dto)
        {
            if (!await _repository.ExisteConsultaAsync(dto.ConsultaId))
                return (false, "La consulta no existe o está eliminada.");

            var tratamiento = new Tratamiento
            {
                ConsultaId = dto.ConsultaId,
                Descripcion = dto.Descripcion,
                Medicamento = dto.Medicamento,
                Dosis = dto.Dosis,
                DuracionDias = dto.DuracionDias,
                Costo = dto.Costo,
                Eliminado = false
            };

            await _repository.AgregarAsync(tratamiento);

            bool guardado = await _repository.GuardarCambiosAsync();

            return guardado
                ? (true, "Tratamiento creado correctamente.")
                : (false, "No se pudo guardar el tratamiento.");
        }

        // ACTUALIZAR
        public async Task<(bool Exito, string Mensaje)> ActualizarAsync(
            int id,
            ActualizarTratamientoDto dto)
        {
            var tratamiento =
                await _repository.ObtenerConConsultaPorIdAsync(id);

            if (tratamiento == null)
                return (false, "Tratamiento no encontrado.");

            if (!await _repository.ExisteConsultaAsync(dto.ConsultaId))
                return (false, "La consulta no existe o está eliminada.");

            tratamiento.ConsultaId = dto.ConsultaId;
            tratamiento.Descripcion = dto.Descripcion;
            tratamiento.Medicamento = dto.Medicamento;
            tratamiento.Dosis = dto.Dosis;
            tratamiento.DuracionDias = dto.DuracionDias;
            tratamiento.Costo = dto.Costo;

            _repository.Actualizar(tratamiento);

            bool guardado = await _repository.GuardarCambiosAsync();

            return guardado
                ? (true, "Tratamiento actualizado correctamente.")
                : (false, "No se pudo actualizar el tratamiento.");
        }

        // ELIMINAR
        public async Task<(bool Exito, string Mensaje)> EliminarAsync(int id)
        {
            var tratamiento =
                await _repository.ObtenerConConsultaPorIdAsync(id);

            if (tratamiento == null)
                return (false, "Tratamiento no encontrado.");

            _repository.Eliminar(tratamiento);

            bool guardado = await _repository.GuardarCambiosAsync();

            return guardado
                ? (true, "Tratamiento eliminado correctamente.")
                : (false, "No se pudo eliminar el tratamiento.");
        }

        // ==========================================
        // CREAR FILTROS
        // ==========================================
        private static Expression<Func<Tratamiento, bool>> CrearFiltro(
            TratamientoQueryDto query)
        {
            string? descripcion =
                string.IsNullOrWhiteSpace(query.Descripcion)
                    ? null
                    : query.Descripcion.Trim();

            string? medicamento =
                string.IsNullOrWhiteSpace(query.Medicamento)
                    ? null
                    : query.Medicamento.Trim();

            int? consultaId = query.ConsultaId;

            return t =>
                (!consultaId.HasValue ||
                    t.ConsultaId == consultaId.Value) &&

                (descripcion == null ||
                    t.Descripcion.Contains(descripcion)) &&

                (medicamento == null ||
                    (t.Medicamento != null &&
                     t.Medicamento.Contains(medicamento)));
        }

        // ==========================================
        // CREAR ORDENAMIENTO
        // ==========================================
        private static Func<IQueryable<Tratamiento>,
            IOrderedQueryable<Tratamiento>> CrearOrdenamiento(
                TratamientoQueryDto query)
        {
            string ordenarPor =
                string.IsNullOrWhiteSpace(query.OrdenarPor)
                    ? "Id"
                    : query.OrdenarPor.ToLowerInvariant();

            return ordenarPor switch
            {
                "id" => query.Descendente
                    ? q => q.OrderByDescending(t => t.Id)
                    : q => q.OrderBy(t => t.Id),

                "descripcion" => query.Descendente
                    ? q => q.OrderByDescending(t => t.Descripcion)
                            .ThenBy(t => t.Id)
                    : q => q.OrderBy(t => t.Descripcion)
                            .ThenBy(t => t.Id),

                "medicamento" => query.Descendente
                    ? q => q.OrderByDescending(t => t.Medicamento)
                            .ThenBy(t => t.Id)
                    : q => q.OrderBy(t => t.Medicamento)
                            .ThenBy(t => t.Id),

                "costo" => query.Descendente
                    ? q => q.OrderByDescending(t => t.Costo)
                            .ThenBy(t => t.Id)
                    : q => q.OrderBy(t => t.Costo)
                            .ThenBy(t => t.Id),

                "duraciondias" => query.Descendente
                    ? q => q.OrderByDescending(t => t.DuracionDias)
                            .ThenBy(t => t.Id)
                    : q => q.OrderBy(t => t.DuracionDias)
                            .ThenBy(t => t.Id),

                _ => throw new ArgumentException(
                    "OrdenarPor solo admite Id, Descripcion, Medicamento, Costo o DuracionDias.")
            };
        }

        // ==========================================
        // PAGINACION CON FILTROS Y ORDENAMIENTO
        // ==========================================
        public async Task<PagedResultDto<TratamientoDto>> ObtenerPaginadoAsync(
            TratamientoQueryDto query)
        {
            if (query.PageNumber < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(query.PageNumber),
                    "El número de página debe ser mayor que cero.");

            if (query.PageSize < 1)
                throw new ArgumentOutOfRangeException(
                    nameof(query.PageSize),
                    "El tamaño de página debe ser mayor que cero.");

            var (items, totalCount) =
                await _repository.ObtenerPaginadoAsync(
                    query.PageNumber,
                    query.PageSize,
                    filtro: CrearFiltro(query),
                    ordenar: CrearOrdenamiento(query),
                    incluir: q => q.Include(t => t.Consulta)
                );

            var itemsDto = items
                .Select(ConvertirDto)
                .ToList();

            return new PagedResultDto<TratamientoDto>
            {
                Items = itemsDto,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(
                    totalCount / (double)query.PageSize)
            };
        }
    }
}
