
using Microsoft.EntityFrameworkCore;
using SanCarlitos.Data;
using SanCarlitos.Dtos;
using SanCarlitos.Dtos.Consulta;
using SanCarlitos.Dtos.Paginacion;
using SanCarlitos.Models;
using SanCarlitos.Repositories.Interfaces;
using SanCarlitos.Services.Interfaces;
using System.Data;
using System.Linq.Expressions;

namespace SanCarlitos.Services
{
    public class ConsultaService : IConsultaService
    {
        private readonly IConsultaRepository _repository;
        private readonly VeterinariaContext _context;

        public ConsultaService(
            IConsultaRepository repository,
            VeterinariaContext context)
        {
            _repository = repository;
            _context = context;
        }

        // CONVERTIR CONSULTA A DTO
        private static ConsultaDto ConvertirDto(Consulta c)
        {
            return new ConsultaDto
            {
                Id = c.Id,
                MascotaId = c.MascotaId,
                MascotaNombre = c.Mascota?.Nombre ?? string.Empty,
                VeterinarioId = c.VeterinarioId,
                VeterinarioNombre = c.Veterinario == null
                    ? string.Empty
                    : $"{c.Veterinario.Nombre} {c.Veterinario.Apellido}".Trim(),
                FechaConsulta = c.FechaConsulta,
                Motivo = c.Motivo,
                Diagnostico = c.Diagnostico,
                Costo = c.Costo
            };
        }

        // OBTENER TODAS LAS CONSULTAS
        public async Task<List<ConsultaDto>> ObtenerTodasAsync()
        {
            var consultas =
                await _repository.ObtenerTodasConRelacionesAsync();

            return consultas.Select(ConvertirDto).ToList();
        }

        // OBTENER CONSULTA POR ID
        public async Task<ConsultaDto?> ObtenerPorIdAsync(int id)
        {
            var consulta =
                await _repository.ObtenerConRelacionesPorIdAsync(id);

            return consulta == null
                ? null
                : ConvertirDto(consulta);
        }

        // OBTENER CONSULTAS POR MASCOTA
        public async Task<List<ConsultaDto>> ObtenerPorMascotaAsync(
            int mascotaId)
        {
            var consultas =
                await _repository.ObtenerPorMascotaAsync(mascotaId);

            return consultas.Select(ConvertirDto).ToList();
        }

        // OBTENER CONSULTAS POR VETERINARIO
        public async Task<List<ConsultaDto>> ObtenerPorVeterinarioAsync(
            int veterinarioId)
        {
            var consultas =
                await _repository.ObtenerPorVeterinarioAsync(veterinarioId);

            return consultas.Select(ConvertirDto).ToList();
        }

        // CREAR CONSULTA
        // Reutiliza ProgramarAsync para validar disponibilidad.
        public async Task<(bool Exito, string Mensaje)> CrearAsync(
            CrearConsultaDto dto)
        {
            return await ProgramarAsync(dto);
        }

        // RF-02: PROGRAMAR CONSULTA VALIDANDO DISPONIBILIDAD
        public async Task<(bool Exito, string Mensaje)> ProgramarAsync(
            CrearConsultaDto dto)
        {
            if (dto.FechaConsulta <= DateTime.Now)
            {
                return (false,
                    "La fecha de la consulta debe ser futura.");
            }

            if (string.IsNullOrWhiteSpace(dto.Motivo))
            {
                return (false,
                    "El motivo de la consulta es obligatorio.");
            }

            if (dto.Costo < 0)
            {
                return (false,
                    "El costo no puede ser negativo.");
            }

            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                if (!await _repository.ExisteMascotaAsync(dto.MascotaId))
                {
                    await transaccion.RollbackAsync();

                    return (false,
                        "La mascota no existe o está eliminada.");
                }

                if (!await _repository.ExisteVeterinarioAsync(
                    dto.VeterinarioId))
                {
                    await transaccion.RollbackAsync();

                    return (false,
                        "El veterinario no existe o está eliminado.");
                }

                var consulta = new Consulta
                {
                    MascotaId = dto.MascotaId,
                    VeterinarioId = dto.VeterinarioId,
                    FechaConsulta = dto.FechaConsulta,
                    Motivo = dto.Motivo.Trim(),
                    Diagnostico = dto.Diagnostico,
                    Costo = dto.Costo,
                    Eliminado = false
                };

                var consultaEncontrada =
                    await _repository.VerificacionDisponibilidadConsulta(
                        consulta);

                if (consultaEncontrada != null)
                {
                    await transaccion.RollbackAsync();

                    return (false,
                        "409: El veterinario ya tiene una consulta " +
                        "programada en ese horario. Seleccione otro horario.");
                }

                await _repository.AgregarAsync(consulta);

                bool guardado =
                    await _repository.GuardarCambiosAsync();

                if (!guardado)
                {
                    await transaccion.RollbackAsync();

                    return (false,
                        "No se pudo guardar la consulta.");
                }

                await transaccion.CommitAsync();

                return (true,
                    "Consulta programada correctamente.");
            }
            catch
            {
                await transaccion.RollbackAsync();
                throw;
            }
        }

        // ACTUALIZAR CONSULTA
        public async Task<(bool Exito, string Mensaje)> ActualizarAsync(
            int id,
            ActualizarConsultaDto dto)
        {
            var consulta =
                await _repository.ObtenerConRelacionesPorIdAsync(id);

            if (consulta == null)
            {
                return (false, "Consulta no encontrada.");
            }

            if (dto.FechaConsulta <= DateTime.Now)
            {
                return (false,
                    "La fecha de la consulta debe ser futura.");
            }

            if (string.IsNullOrWhiteSpace(dto.Motivo))
            {
                return (false,
                    "El motivo de la consulta es obligatorio.");
            }

            if (dto.Costo < 0)
            {
                return (false,
                    "El costo no puede ser negativo.");
            }

            if (!await _repository.ExisteMascotaAsync(dto.MascotaId))
            {
                return (false,
                    "La mascota no existe o está eliminada.");
            }

            if (!await _repository.ExisteVeterinarioAsync(
                dto.VeterinarioId))
            {
                return (false,
                    "El veterinario no existe o está eliminado.");
            }

            consulta.MascotaId = dto.MascotaId;
            consulta.VeterinarioId = dto.VeterinarioId;
            consulta.FechaConsulta = dto.FechaConsulta;
            consulta.Motivo = dto.Motivo.Trim();
            consulta.Diagnostico = dto.Diagnostico;
            consulta.Costo = dto.Costo;

            _repository.Actualizar(consulta);

            bool guardado =
                await _repository.GuardarCambiosAsync();

            return guardado
                ? (true, "Consulta actualizada correctamente.")
                : (false, "No se pudo actualizar la consulta.");
        }

        // ELIMINACIÓN LÓGICA
        public async Task<(bool Exito, string Mensaje)> EliminarAsync(
            int id)
        {
            var consulta =
                await _repository.ObtenerConRelacionesPorIdAsync(id);

            if (consulta == null)
            {
                return (false, "Consulta no encontrada.");
            }

            _repository.Eliminar(consulta);

            bool guardado =
                await _repository.GuardarCambiosAsync();

            return guardado
                ? (true, "Consulta eliminada correctamente.")
                : (false, "No se pudo eliminar la consulta.");
        }

        // RF-03: CREAR CONSULTA CON VARIOS TRATAMIENTOS
        // UTILIZANDO UNA SOLA TRANSACCIÓN
        public async Task<(
            bool Exito,
            string Mensaje,
            int? ConsultaId,
            decimal? CostoTotal)> CrearCompletaAsync(
                CrearConsultaCompletaDto dto)
        {
            if (dto.FechaConsulta <= DateTime.Now)
            {
                return (
                    false,
                    "La fecha de consulta debe ser futura.",
                    null,
                    null);
            }

            if (string.IsNullOrWhiteSpace(dto.Motivo) ||
                dto.Motivo.Trim().Length < 3 ||
                dto.Motivo.Trim().Length > 250)
            {
                return (
                    false,
                    "El motivo debe tener entre 3 y 250 caracteres.",
                    null,
                    null);
            }

            if (dto.Costo < 0 || dto.Costo > 1000000)
            {
                return (
                    false,
                    "El costo de la consulta no es válido.",
                    null,
                    null);
            }

            // Validar el diagnóstico cuando se proporciona.
            if (dto.Diagnostico != null &&
                dto.Diagnostico.Trim().Length > 1000)
            {
                return (
                    false,
                    "El diagnóstico no puede superar los 1000 caracteres.",
                    null,
                    null);
            }

            if (dto.Tratamientos == null ||
                dto.Tratamientos.Count == 0)
            {
                return (
                    false,
                    "Debe registrar al menos un tratamiento.",
                    null,
                    null);
            }

            foreach (var t in dto.Tratamientos)
            {
                if (string.IsNullOrWhiteSpace(t.Descripcion) ||
                    t.Descripcion.Trim().Length > 300 ||
                    string.IsNullOrWhiteSpace(t.Medicamento) ||
                    t.Medicamento.Trim().Length > 150 ||
                    string.IsNullOrWhiteSpace(t.Dosis) ||
                    t.Dosis.Trim().Length > 100 ||
                    t.DuracionDias < 1 ||
                    t.DuracionDias > 3650 ||
                    t.Costo < 0 ||
                    t.Costo > 1000000)
                {
                    return (
                        false,
                        "Uno o más tratamientos contienen datos inválidos.",
                        null,
                        null);
                }
            }

            await using var transaccion =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                if (!await _repository.ExisteMascotaAsync(dto.MascotaId))
                {
                    await transaccion.RollbackAsync();

                    return (
                        false,
                        "La mascota no existe o está eliminada.",
                        null,
                        null);
                }

                if (!await _repository.ExisteVeterinarioAsync(
                    dto.VeterinarioId))
                {
                    await transaccion.RollbackAsync();

                    return (
                        false,
                        "El veterinario no existe o está eliminado.",
                        null,
                        null);
                }

                var consulta = new Consulta
                {
                    MascotaId = dto.MascotaId,
                    VeterinarioId = dto.VeterinarioId,
                    FechaConsulta = dto.FechaConsulta,
                    Motivo = dto.Motivo.Trim(),

                    // NUEVO: guardar el diagnóstico.
                    Diagnostico = string.IsNullOrWhiteSpace(dto.Diagnostico)
                        ? null
                        : dto.Diagnostico.Trim(),

                    Costo = dto.Costo,
                    Eliminado = false
                };

                var conflicto =
                    await _repository.VerificacionDisponibilidadConsulta(
                        consulta);

                if (conflicto != null)
                {
                    await transaccion.RollbackAsync();

                    return (
                        false,
                        "409: El veterinario ya tiene una consulta " +
                        "programada en ese horario. Seleccione otro horario.",
                        null,
                        null);
                }

                await _repository.AgregarAsync(consulta);

                // Guardar consulta para obtener su ID.
                await _context.SaveChangesAsync();

                var tratamientos = dto.Tratamientos.Select(t =>
                    new Tratamiento
                    {
                        ConsultaId = consulta.Id,
                        Descripcion = t.Descripcion.Trim(),
                        Medicamento = t.Medicamento.Trim(),
                        Dosis = t.Dosis.Trim(),
                        DuracionDias = t.DuracionDias,
                        Costo = t.Costo,
                        Eliminado = false
                    }).ToList();

                await _context.Tratamientos.AddRangeAsync(tratamientos);

                // Guardar tratamientos dentro de la misma transacción.
                await _context.SaveChangesAsync();

                decimal costoTotal =
                    consulta.Costo + tratamientos.Sum(t => t.Costo);

                await transaccion.CommitAsync();

                return (
                    true,
                    "Consulta y tratamientos registrados correctamente.",
                    consulta.Id,
                    costoTotal);
            }
            catch
            {
                await transaccion.RollbackAsync();
                throw;
            }
        }

        // ==========================================
        // FILTROS DE BÚSQUEDA
        // ==========================================
        private static Expression<Func<Consulta, bool>>
            CrearFiltro(ConsultaQueryDto query)
        {
            string? motivo =
                string.IsNullOrWhiteSpace(query.Motivo)
                ? null
                : query.Motivo.Trim();

            string? diagnostico =
                string.IsNullOrWhiteSpace(query.Diagnostico)
                ? null
                : query.Diagnostico.Trim();

            int? mascotaId = query.MascotaId;
            int? veterinarioId = query.VeterinarioId;

            DateTime? fechaDesde = query.FechaDesde;
            DateTime? fechaHasta = query.FechaHasta;

            return c =>
                (!mascotaId.HasValue ||
                    c.MascotaId == mascotaId.Value) &&

                (!veterinarioId.HasValue ||
                    c.VeterinarioId == veterinarioId.Value) &&

                (!fechaDesde.HasValue ||
                    c.FechaConsulta >= fechaDesde.Value) &&

                (!fechaHasta.HasValue ||
                    c.FechaConsulta <= fechaHasta.Value) &&

                (motivo == null ||
                    c.Motivo.Contains(motivo)) &&

                (diagnostico == null ||
                    (c.Diagnostico != null &&
                     c.Diagnostico.Contains(diagnostico)));
        }

        // ==========================================
        // ORDENAMIENTO
        // ==========================================
        private static Func<IQueryable<Consulta>,
            IOrderedQueryable<Consulta>>
            CrearOrdenamiento(ConsultaQueryDto query)
        {
            return query.OrdenarPor.ToLowerInvariant() switch
            {
                "fechaconsulta" => query.Descendente
                    ? q => q.OrderByDescending(c => c.FechaConsulta)
                            .ThenBy(c => c.Id)
                    : q => q.OrderBy(c => c.FechaConsulta)
                            .ThenBy(c => c.Id),

                "costo" => query.Descendente
                    ? q => q.OrderByDescending(c => c.Costo)
                            .ThenBy(c => c.Id)
                    : q => q.OrderBy(c => c.Costo)
                            .ThenBy(c => c.Id),

                "motivo" => query.Descendente
                    ? q => q.OrderByDescending(c => c.Motivo)
                            .ThenBy(c => c.Id)
                    : q => q.OrderBy(c => c.Motivo)
                            .ThenBy(c => c.Id),

                "id" => query.Descendente
                    ? q => q.OrderByDescending(c => c.Id)
                    : q => q.OrderBy(c => c.Id),

                _ => throw new ArgumentException(
                    "OrdenarPor solo admite Id, FechaConsulta, Costo o Motivo.")
            };
        }

        // ==========================================
        // PAGINACIÓN Y FILTROS
        // ==========================================
        public async Task<PagedResultDto<ConsultaDto>>
            ObtenerPaginadoAsync(ConsultaQueryDto query)
        {
            var (items, totalCount) =
                await _repository.ObtenerPaginadoAsync(
                    query.PageNumber,
                    query.PageSize,
                    filtro: CrearFiltro(query),
                    ordenar: CrearOrdenamiento(query),
                    incluir: q => q
                        .Include(c => c.Mascota)
                        .Include(c => c.Veterinario)
                );

            var itemsDto = items
                .Select(ConvertirDto)
                .ToList();

            return new PagedResultDto<ConsultaDto>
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
