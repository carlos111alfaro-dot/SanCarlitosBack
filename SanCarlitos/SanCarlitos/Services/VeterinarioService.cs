
using AutoMapper;
using SanCarlitos.Dtos.Paginacion;
using SanCarlitos.Dtos.Veterinario;
using SanCarlitos.Models;
using SanCarlitos.Services.Interfaces;
using SanCarlitos.UnitOfWork.Interfaces;
using System.Linq.Expressions;

namespace SanCarlitos.Services
{
    public class VeterinarioService : IVeterinarioService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public VeterinarioService(
            IUnitOfWork unitOfWork,
            IMapper mapper)
        {
            _mapper = mapper;
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> ActualizarAsync(
            int id,
            ActualizarVeterinarioDto dto)
        {
            var veterinario = await _unitOfWork
                .Veterinarios.ObtenerPorIdAsync(id);

            if (veterinario == null)
                return false;

            _mapper.Map(dto, veterinario);

            await _unitOfWork.GuardarCambiosAsync();

            return true;
        }

        public async Task<VeterinarioDto> CrearAsync(
            CrearVeterinarioDto dto)
        {
            var veterinario =
                _mapper.Map<Veterinario>(dto);

            await _unitOfWork.Veterinarios
                .AgregarAsync(veterinario);

            await _unitOfWork.GuardarCambiosAsync();

            return _mapper.Map<VeterinarioDto>(
                veterinario);
        }

        public async Task<bool> EliminarAsync(int id)
        {
            var veterinario = await _unitOfWork
                .Veterinarios.ObtenerPorIdAsync(id);

            if (veterinario == null)
                return false;

            _unitOfWork.Veterinarios.Eliminar(veterinario);

            await _unitOfWork.GuardarCambiosAsync();

            return true;
        }

        public async Task<VeterinarioDto?> ObtenerPorIdAsync(int id)
        {
            var veterinario = await _unitOfWork
                .Veterinarios.ObtenerPorIdAsync(id);

            if (veterinario == null)
                return null;

            return _mapper.Map<VeterinarioDto>(
                veterinario);
        }

        public async Task<List<VeterinarioDto>> ObtenerTodosAsync()
        {
            var veterinarios = await _unitOfWork
                .Veterinarios.ObtenerTodosAsync();

            return _mapper.Map<List<VeterinarioDto>>(
                veterinarios);
        }

        // FILTROS DE BUSQUEDA
        private static Expression<Func<Veterinario, bool>>
            CrearFiltro(VeterinarioQueryDto query)
        {
            string? nombre = string.IsNullOrWhiteSpace(query.Nombre)
                ? null : query.Nombre.Trim();

            string? apellido = string.IsNullOrWhiteSpace(query.Apellido)
                ? null : query.Apellido.Trim();

            string? especialidad =
                string.IsNullOrWhiteSpace(query.Especialidad)
                ? null : query.Especialidad.Trim();

            string? matricula =
                string.IsNullOrWhiteSpace(query.MatriculaProfesional)
                ? null : query.MatriculaProfesional.Trim();

            return v =>
                (nombre == null ||
                    v.Nombre.Contains(nombre)) &&

                (apellido == null ||
                    v.Apellido.Contains(apellido)) &&

                (especialidad == null ||
                    v.Especialidad.Contains(especialidad)) &&

                (matricula == null ||
                    v.MatriculaProfesional.Contains(matricula));
        }

        // ORDENAMIENTO
        private static Func<IQueryable<Veterinario>,
            IOrderedQueryable<Veterinario>>
            CrearOrdenamiento(VeterinarioQueryDto query)
        {
            return query.OrdenarPor.ToLowerInvariant() switch
            {
                "nombre" => query.Descendente
                    ? q => q.OrderByDescending(v => v.Nombre)
                            .ThenBy(v => v.Id)
                    : q => q.OrderBy(v => v.Nombre)
                            .ThenBy(v => v.Id),

                "apellido" => query.Descendente
                    ? q => q.OrderByDescending(v => v.Apellido)
                            .ThenBy(v => v.Id)
                    : q => q.OrderBy(v => v.Apellido)
                            .ThenBy(v => v.Id),

                "id" => query.Descendente
                    ? q => q.OrderByDescending(v => v.Id)
                    : q => q.OrderBy(v => v.Id),

                _ => throw new ArgumentException(
                    "OrdenarPor solo admite Id, Nombre o Apellido.")
            };
        }

        // PAGINACION
        public async Task<PagedResultDto<VeterinarioDto>>
            ObtenerPaginadoAsync(VeterinarioQueryDto query)
        {
            var (items, totalCount) =
                await _unitOfWork.Veterinarios.ObtenerPaginadoAsync(
                    query.PageNumber,
                    query.PageSize,
                    filtro: CrearFiltro(query),
                    ordenar: CrearOrdenamiento(query)
                );

            var itemsDto =
                _mapper.Map<List<VeterinarioDto>>(items);

            return new PagedResultDto<VeterinarioDto>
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
