
using AutoMapper;
using Microsoft.AspNetCore.Identity;
using SanCarlitos.Dtos.Paginacion;
using SanCarlitos.Dtos.Usuario;
using SanCarlitos.Models;
using SanCarlitos.Services.Interfaces;
using SanCarlitos.UnitOfWork.Interfaces;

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

        public async Task<IEnumerable<UsuarioDto>> ObtenerTodosAsync()
        {
            var usuarios = await _unitOfWork.Usuarios.ObtenerTodosAsync();

            return _mapper.Map<IEnumerable<UsuarioDto>>(usuarios);
        }

        public async Task<UsuarioDto?> ObtenerPorIdAsync(int id)
        {
            if (id <= 0)
                throw new ArgumentException(
                    "El ID del usuario no es válido.");

            var usuario =
                await _unitOfWork.Usuarios.ObtenerPorIdAsync(id);

            if (usuario == null || usuario.Eliminado)
                return null;

            return _mapper.Map<UsuarioDto>(usuario);
        }

        public async Task<UsuarioDto> CrearAsync(CrearUsuarioDto dto)
        {
            string nombreUsuario = dto.NombreUsuario.Trim();
            string correo = dto.Correo.Trim();
            string rol = dto.Rol.Trim();

            if (string.IsNullOrWhiteSpace(rol))
                throw new ArgumentException("Debe seleccionar un rol.");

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
            usuario.Rol = rol;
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

        public async Task<UsuarioDto?> ActualizarAsync(
            int id,
            ActualizarUsuarioDto dto)
        {
            if (id <= 0)
                throw new ArgumentException(
                    "El ID del usuario no es válido.");

            var usuario =
                await _unitOfWork.Usuarios.ObtenerPorIdAsync(id);

            if (usuario == null || usuario.Eliminado)
                return null;

            string nombreUsuario = dto.NombreUsuario.Trim();
            string correo = dto.Correo.Trim();
            string rol = dto.Rol.Trim();

            if (string.IsNullOrWhiteSpace(rol))
                throw new ArgumentException("Debe seleccionar un rol.");

            if (await _unitOfWork.Usuarios
                .ExisteNombreUsuarioAsync(nombreUsuario, id))
            {
                throw new InvalidOperationException(
                    "El nombre de usuario ya está registrado.");
            }

            if (await _unitOfWork.Usuarios
                .ExisteCorreoAsync(correo, id))
            {
                throw new InvalidOperationException(
                    "El correo electrónico ya está registrado.");
            }

            // Conservar el estado y los datos protegidos.
            bool estadoOriginal = usuario.Activo;
            bool eliminadoOriginal = usuario.Eliminado;
            DateTime fechaRegistroOriginal = usuario.FechaRegistro;

            _mapper.Map(dto, usuario);

            usuario.NombreUsuario = nombreUsuario;
            usuario.Correo = correo;
            usuario.Rol = rol;

            usuario.Activo = estadoOriginal;
            usuario.Eliminado = eliminadoOriginal;
            usuario.FechaRegistro = fechaRegistroOriginal;

            _unitOfWork.Usuarios.Actualizar(usuario);
            await _unitOfWork.GuardarCambiosAsync();

            return _mapper.Map<UsuarioDto>(usuario);
        }

        public async Task<bool> CambiarEstadoAsync(
            int id,
            bool activo)
        {
            if (id <= 0)
                throw new ArgumentException(
                    "El ID del usuario no es válido.");

            var usuario =
                await _unitOfWork.Usuarios.ObtenerPorIdAsync(id);

            if (usuario == null || usuario.Eliminado)
                return false;

            usuario.Activo = activo;

            _unitOfWork.Usuarios.Actualizar(usuario);
            await _unitOfWork.GuardarCambiosAsync();

            return true;
        }

        public async Task<bool> EliminarAsync(int id)
        {
            if (id <= 0)
                throw new ArgumentException(
                    "El ID del usuario no es válido.");

            var usuario =
                await _unitOfWork.Usuarios.ObtenerPorIdAsync(id);

            if (usuario == null || usuario.Eliminado)
                return false;

            _unitOfWork.Usuarios.Eliminar(usuario);
            await _unitOfWork.GuardarCambiosAsync();

            return true;
        }

        public async Task<bool> CambiarPasswordAsync(
            int id,
            CambiarPasswordDto dto)
        {
            if (id <= 0)
                throw new ArgumentException(
                    "El ID del usuario no es válido.");

            var usuario =
                await _unitOfWork.Usuarios.ObtenerPorIdAsync(id);

            if (usuario == null || usuario.Eliminado)
                return false;

            var resultado =
                _passwordHasher.VerifyHashedPassword(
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

        public async Task<PagedResultDto<UsuarioDto>> ObtenerPaginadoAsync(
            UsuarioQueryDto query)
        {
            // Normalizar los textos recibidos.
            string? busqueda = Normalizar(query.Busqueda);
            string? nombreUsuario = Normalizar(query.NombreUsuario);
            string? correo = Normalizar(query.Correo);
            string? rol = Normalizar(query.Rol);

            // Aplicar la búsqueda general y los filtros específicos.
            var (usuarios, totalCount) =
                await _unitOfWork.Usuarios.ObtenerPaginadoAsync(
                    query.PageNumber,
                    query.PageSize,
                    u =>
                        !u.Eliminado
                        &&
                        (
                            busqueda == null
                            ||
                            (
                                u.NombreUsuario != null
                                && u.NombreUsuario.Contains(busqueda)
                            )
                            ||
                            (
                                u.Correo != null
                                && u.Correo.Contains(busqueda)
                            )
                            ||
                            (
                                u.Rol != null
                                && u.Rol.Contains(busqueda)
                            )
                        )
                        &&
                        (
                            nombreUsuario == null
                            ||
                            (
                                u.NombreUsuario != null
                                && u.NombreUsuario.Contains(nombreUsuario)
                            )
                        )
                        &&
                        (
                            correo == null
                            ||
                            (
                                u.Correo != null
                                && u.Correo.Contains(correo)
                            )
                        )
                        &&
                        (
                            rol == null
                            ||
                            (
                                u.Rol != null
                                && u.Rol.Contains(rol)
                            )
                        ),
                    ordenar: CrearOrdenamiento(query));

            var usuariosDto =
                _mapper.Map<List<UsuarioDto>>(usuarios);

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

        private static string? Normalizar(string? valor)
        {
            return string.IsNullOrWhiteSpace(valor)
                ? null
                : valor.Trim();
        }

        private Func<IQueryable<Usuario>, IOrderedQueryable<Usuario>>
            CrearOrdenamiento(UsuarioQueryDto query)
        {
            string ordenarPor =
                string.IsNullOrWhiteSpace(query.OrdenarPor)
                    ? "Id"
                    : query.OrdenarPor.Trim().ToLowerInvariant();

            return ordenarPor switch
            {
                "nombreusuario" => query.Descendente
                    ? q => q.OrderByDescending(u => u.NombreUsuario)
                        .ThenBy(u => u.Id)
                    : q => q.OrderBy(u => u.NombreUsuario)
                        .ThenBy(u => u.Id),

                "correo" => query.Descendente
                    ? q => q.OrderByDescending(u => u.Correo)
                        .ThenBy(u => u.Id)
                    : q => q.OrderBy(u => u.Correo)
                        .ThenBy(u => u.Id),

                "rol" => query.Descendente
                    ? q => q.OrderByDescending(u => u.Rol)
                        .ThenBy(u => u.Id)
                    : q => q.OrderBy(u => u.Rol)
                        .ThenBy(u => u.Id),

                _ => query.Descendente
                    ? q => q.OrderByDescending(u => u.Id)
                    : q => q.OrderBy(u => u.Id)
            };
        }
    }
}
