using AutoMapper;
using SanCarlitos.Dtos.Paginacion;
using SanCarlitos.Dtos.Propietario;
using SanCarlitos.Models;
using SanCarlitos.Services.Interfaces;
using SanCarlitos.UnitOfWork.Interfaces;
using System.Linq.Expressions;

namespace SanCarlitos.Services
{
    public class PropietarioService : IPropietarioService
    {
        private readonly IMapper _mapper;
        private readonly IUnitOfWork _unitOfWork;

        public PropietarioService(
            IMapper mapper,
            IUnitOfWork unitOfWork)
        {
            _mapper = mapper;
            _unitOfWork = unitOfWork;
        }

        public async Task<List<PropietarioDto>> ObtenerTodosAsync()
        {
            var propietarios = await _unitOfWork
                .Propietarios.ObtenerTodosAsync();

            return _mapper.Map<List<PropietarioDto>>(
                propietarios);
        }

        public async Task<PropietarioDto?> ObtenerPorIdAsync(int id)
        {
            var propietario = await _unitOfWork
                .Propietarios.ObtenerPorIdAsync(id);

            if (propietario == null)
                return null;

            return _mapper.Map<PropietarioDto>(
                propietario);
        }

        public async Task<PropietarioDto> CrearAsync(
            CrearPropietarioDto dto)
        {
            var propietario =
                _mapper.Map<Propietario>(dto);

            await _unitOfWork.Propietarios
                .AgregarAsync(propietario);

            await _unitOfWork.GuardarCambiosAsync();

            return _mapper.Map<PropietarioDto>(
                propietario);
        }

        public async Task<bool> ActualizarAsync(
            int id,
            ActualizarPropietarioDto dto)
        {
            var propietario = await _unitOfWork
                .Propietarios.ObtenerPorIdAsync(id);

            if (propietario == null)
                return false;

            _mapper.Map(dto, propietario);

            await _unitOfWork.GuardarCambiosAsync();

            return true;
        }

        public async Task<bool> EliminarAsync(int id)
        {
            var propietario = await _unitOfWork
                .Propietarios.ObtenerPorIdAsync(id);

            if (propietario == null)
                return false;

            var mascotas = await _unitOfWork
                .Mascotas.ObtenerPorPropietarioAsync(id);

            if (mascotas.Count > 0)
            {
                throw new InvalidOperationException(
                    "No se puede eliminar el propietario " +
                    "porque tiene mascotas activas.");
            }

            _unitOfWork.Propietarios.Eliminar(
                propietario);

            await _unitOfWork.GuardarCambiosAsync();

            return true;
        }

        // FILTROS DE BÚSQUEDA GENERAL
        private static Expression<Func<Propietario, bool>>
            CrearFiltro(PropietarioQueryDto query)
        {
            string? nombre = string.IsNullOrWhiteSpace(query.Nombre)
                ? null
                : query.Nombre.Trim().ToLower();

            string? apellido = string.IsNullOrWhiteSpace(query.Apellido)
                ? null
                : query.Apellido.Trim().ToLower();

            string? celular = string.IsNullOrWhiteSpace(query.Celular)
                ? null
                : query.Celular.Trim().ToLower();

            // BÚSQUEDA GENERAL:
            // Busca por nombre, apellido o celular.
            // Angular debe enviar el mismo texto en los tres campos.
            bool busquedaGeneral =
                nombre != null &&
                apellido != null;

            if (busquedaGeneral)
            {
                if (celular != null)
                {
                    return p =>
                        p.Nombre.ToLower().Contains(nombre!) ||
                        p.Apellido.ToLower().Contains(apellido!) ||
                        (
                            p.Celular != null &&
                            p.Celular.ToLower().Contains(celular)
                        );
                }

                return p =>
                    p.Nombre.ToLower().Contains(nombre!) ||
                    p.Apellido.ToLower().Contains(apellido!);
            }

            // FILTROS INDEPENDIENTES:
            // Permite filtrar por uno o varios campos específicos.
            return p =>
                (nombre == null ||
                    p.Nombre.ToLower().Contains(nombre)) &&

                (apellido == null ||
                    p.Apellido.ToLower().Contains(apellido)) &&

                (celular == null ||
                    (
                        p.Celular != null &&
                        p.Celular.ToLower().Contains(celular)
                    ));
        }

        // ORDENAMIENTO
        private static Func<IQueryable<Propietario>,
            IOrderedQueryable<Propietario>>
            CrearOrdenamiento(PropietarioQueryDto query)
        {
            return query.OrdenarPor.ToLowerInvariant() switch
            {
                "nombre" => query.Descendente
                    ? q => q.OrderByDescending(p => p.Nombre)
                            .ThenBy(p => p.Id)
                    : q => q.OrderBy(p => p.Nombre)
                            .ThenBy(p => p.Id),

                "apellido" => query.Descendente
                    ? q => q.OrderByDescending(p => p.Apellido)
                            .ThenBy(p => p.Id)
                    : q => q.OrderBy(p => p.Apellido)
                            .ThenBy(p => p.Id),

                "id" => query.Descendente
                    ? q => q.OrderByDescending(p => p.Id)
                    : q => q.OrderBy(p => p.Id),

                _ => throw new ArgumentException(
                    "OrdenarPor solo admite Id, Nombre o Apellido.")
            };
        }

        // PAGINACIÓN
        public async Task<PagedResultDto<PropietarioDto>>
            ObtenerPaginadoAsync(PropietarioQueryDto query)
        {
            var (items, totalCount) =
                await _unitOfWork.Propietarios.ObtenerPaginadoAsync(
                    query.PageNumber,
                    query.PageSize,
                    filtro: CrearFiltro(query),
                    ordenar: CrearOrdenamiento(query)
                );

            var itemsDto =
                _mapper.Map<List<PropietarioDto>>(items);

            return new PagedResultDto<PropietarioDto>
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