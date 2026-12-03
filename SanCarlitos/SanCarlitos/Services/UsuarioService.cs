
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using SanCarlitos.Dtos.Paginacion;
using SanCarlitos.Dtos.Usuario;
using SanCarlitos.Models;
using SanCarlitos.Services.Interfaces;
using SanCarlitos.UnitOfWork.Interfaces;
using System.Linq.Expressions;

namespace SanCarlitos.Services
{
    public class UsuarioService : IUsuarioService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IPasswordHasher<Usuario> _passwordHasher;

        public UsuarioService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            IPasswordHasher<Usuario> passwordHasher)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _passwordHasher = passwordHasher;
        }

        // OBTENER TODOS
        public async Task<IEnumerable<UsuarioDto>> ObtenerTodosAsync()
        {
            var usuarios = await _unitOfWork.Usuarios.ObtenerTodosAsync();

            return _mapper.Map<IEnumerable<UsuarioDto>>(usuarios);
        }

        // OBTENER POR ID
        public async Task<UsuarioDto?> ObtenerPorIdAsync(int id)
        {
            if (id <= 0)
                throw new ArgumentException(
                    "El ID del usuario no es válido.");

            var usuario = await _unitOfWork.Usuarios.ObtenerPorIdAsync(id);

            if (usuario == null || usuario.Eliminado)
                return null;

            return _mapper.Map<UsuarioDto>(usuario);
        }

        // CREAR
        public async Task<UsuarioDto> CrearAsync(CrearUsuarioDto dto)
        {
            string nombreUsuario = dto.NombreUsuario.Trim();
            string correo = dto.Correo.Trim();

            if (await _unitOfWork.Usuarios
                .ExisteNombreUsuarioAsync(nombreUsuario))
            {
                throw new InvalidOperationException(
                    "El nombre de usuario ya está registrado.");
            }

            if (await _unitOfWork.Usuarios.ExisteCorreoAsync(correo))
            {
                throw new InvalidOperationException(
                    "El correo electrónico ya está registrado.");
            }

            var usuario = _mapper.Map<Usuario>(dto);

            usuario.NombreUsuario = nombreUsuario;
            usuario.Correo = correo;
            usuario.Rol = "Usuario, Administrador";
            usuario.Activo = true;
            usuario.Eliminado = false;
            usuario.FechaRegistro = DateTime.UtcNow;

            usuario.PasswordHash = _passwordHasher.HashPassword(
                usuario,
                dto.Password);

            await _unitOfWork.Usuarios.AgregarAsync(usuario);
            await _unitOfWork.GuardarCambiosAsync();

            return _mapper.Map<UsuarioDto>(usuario);
        }

        // ACTUALIZAR

        public async Task<UsuarioDto?> ActualizarAsync(
            int id,
            ActualizarUsuarioDto dto)
        {
            if (id <= 0)
            {
                throw new ArgumentException(
                    "El ID del usuario no es válido.");
            }

            var usuario = await _unitOfWork.Usuarios.ObtenerPorIdAsync(id);

            if (usuario == null || usuario.Eliminado)
            {
                return null;
            }

            string nombreUsuario = dto.NombreUsuario.Trim();
            string correo = dto.Correo.Trim();

            if (await _unitOfWork.Usuarios
                .ExisteNombreUsuarioAsync(nombreUsuario, id))
            {
                throw new InvalidOperationException(
                    "El nombre de usuario ya está registrado.");
            }

            if (await _unitOfWork.Usuarios.ExisteCorreoAsync(correo, id))
            {
                throw new InvalidOperationException(
                    "El correo electrónico ya está registrado.");
            }

            // Guardar el estado actual antes del mapeo.
            bool estadoActual = usuario.Activo;

            // Mapear los datos del DTO.
            _mapper.Map(dto, usuario);

            // Restaurar el estado para evitar cambios accidentales.
            usuario.Activo = estadoActual;

            // Asegurar los valores normalizados.
            usuario.NombreUsuario = nombreUsuario;
            usuario.Correo = correo;

            _unitOfWork.Usuarios.Actualizar(usuario);

            await _unitOfWork.GuardarCambiosAsync();

            return _mapper.Map<UsuarioDto>(usuario);
        }


        // ELIMINAR LÓGICAMENTE

        // ELIMINAR LÓGICAMENTE
        public async Task<bool> EliminarAsync(int id)
        {
            if (id <= 0)
                throw new ArgumentException(
                    "El ID del usuario no es válido.");

            var usuario = await _unitOfWork.Usuarios
                .ObtenerPorIdAsync(id);

            if (usuario == null || usuario.Eliminado)
                return false;

            // Marcar como eliminado sin borrar físicamente el registro.
            usuario.Eliminado = true;

            _unitOfWork.Usuarios.Actualizar(usuario);

            await _unitOfWork.GuardarCambiosAsync();

            return true;
        }


        // CAMBIAR CONTRASEÑA
        public async Task<bool> CambiarPasswordAsync(
            int id,
            CambiarPasswordDto dto)
        {
            if (id <= 0)
                throw new ArgumentException(
                    "El ID del usuario no es válido.");

            var usuario = await _unitOfWork.Usuarios.ObtenerPorIdAsync(id);

            if (usuario == null || usuario.Eliminado)
                return false;

            var resultado = _passwordHasher.VerifyHashedPassword(
                usuario,
                usuario.PasswordHash,
                dto.PasswordActual);

            if (resultado == PasswordVerificationResult.Failed)
            {
                throw new InvalidOperationException(
                    "La contraseña actual es incorrecta.");
            }

            if (dto.PasswordActual == dto.PasswordNueva)
            {
                throw new InvalidOperationException(
                    "La nueva contraseña debe ser diferente de la actual.");
            }

            usuario.PasswordHash = _passwordHasher.HashPassword(
                usuario,
                dto.PasswordNueva);

            _unitOfWork.Usuarios.Actualizar(usuario);
            await _unitOfWork.GuardarCambiosAsync();

            return true;
        }

        // PAGINACIÓN, BÚSQUEDA, FILTROS Y ORDENAMIENTO
        public async Task<PagedResultDto<UsuarioDto>> ObtenerPaginadoAsync(
            UsuarioQueryDto query)
        {
            if (query == null)
                throw new ArgumentNullException(nameof(query));

            if (query.PageNumber < 1 ||
                query.PageSize < 1 ||
                query.PageSize > 100)
            {
                throw new ArgumentException(
                    "El número de página debe ser mayor que cero " +
                    "y el tamaño debe estar entre 1 y 100.");
            }

            // LIMPIAR LOS FILTROS
            string? busqueda = string.IsNullOrWhiteSpace(query.Busqueda)
                ? null
                : query.Busqueda.Trim();

            string? nombreUsuario =
                string.IsNullOrWhiteSpace(query.NombreUsuario)
                ? null
                : query.NombreUsuario.Trim();

            string? correo = string.IsNullOrWhiteSpace(query.Correo)
                ? null
                : query.Correo.Trim();

            string? rol = string.IsNullOrWhiteSpace(query.Rol)
                ? null
                : query.Rol.Trim();

            // FILTRO GENERAL Y FILTROS ESPECÍFICOS
            Expression<Func<Usuario, bool>> filtro = u =>
                !u.Eliminado &&

                (
                    busqueda == null ||
                    u.NombreUsuario.Contains(busqueda) ||
                    u.Correo.Contains(busqueda)
                ) &&

                (
                    nombreUsuario == null ||
                    u.NombreUsuario.Contains(nombreUsuario)
                ) &&

                (
                    correo == null ||
                    u.Correo.Contains(correo)
                ) &&

                (
                    rol == null ||
                    u.Rol == rol
                ) &&

                (
                    !query.Activo.HasValue ||
                    u.Activo == query.Activo.Value
                );

            // ORDENAMIENTO
            string ordenarPor =
                query.OrdenarPor?.Trim().ToLowerInvariant() ?? "id";

            var (usuarios, totalCount) =
                await _unitOfWork.Usuarios.ObtenerPaginadoAsync(
                    query.PageNumber,
                    query.PageSize,
                    filtro: filtro,
                    ordenar: q => ordenarPor switch
                    {
                        "nombreusuario" => query.Descendente
                            ? q.OrderByDescending(u => u.NombreUsuario)
                                .ThenBy(u => u.Id)
                            : q.OrderBy(u => u.NombreUsuario)
                                .ThenBy(u => u.Id),

                        "correo" => query.Descendente
                            ? q.OrderByDescending(u => u.Correo)
                                .ThenBy(u => u.Id)
                            : q.OrderBy(u => u.Correo)
                                .ThenBy(u => u.Id),

                        "rol" => query.Descendente
                            ? q.OrderByDescending(u => u.Rol)
                                .ThenBy(u => u.Id)
                            : q.OrderBy(u => u.Rol)
                                .ThenBy(u => u.Id),

                        "activo" => query.Descendente
                            ? q.OrderByDescending(u => u.Activo)
                                .ThenBy(u => u.Id)
                            : q.OrderBy(u => u.Activo)
                                .ThenBy(u => u.Id),

                        "id" => query.Descendente
                            ? q.OrderByDescending(u => u.Id)
                            : q.OrderBy(u => u.Id),

                        _ => throw new ArgumentException(
                            "OrdenarPor solo admite Id, NombreUsuario, " +
                            "Correo, Rol o Activo.")
                    });

            // MAPEAR LOS RESULTADOS
            var usuariosDto =
                _mapper.Map<List<UsuarioDto>>(usuarios);

            // DEVOLVER RESULTADO PAGINADO
            return new PagedResultDto<UsuarioDto>
            {
                Items = usuariosDto,
                PageNumber = query.PageNumber,
                PageSize = query.PageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(
                    totalCount / (double)query.PageSize)
            };
        }
    }
}
