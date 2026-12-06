
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SanCarlitos.Data;
using SanCarlitos.Dtos.Autenticacion;
using SanCarlitos.Models;
using SanCarlitos.Repositories.Interfaces;
using SanCarlitos.Services.Correo;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace SanCarlitos.Services.Autenticacion
{
    public sealed class AutenticacionService : IAutenticacionService
    {
        private readonly IUsuarioRepository _usuarioRepository;
        private readonly IPasswordHasher<Usuario> _passwordHasher;
        private readonly ITokenService _tokenService;
        private readonly VeterinariaContext _context;
        private readonly IEmailService _emailService;

        private const int MaxIntentos = 5;
        private const int MinutosCodigo = 10;
        private const int MinutosToken = 10;

        public AutenticacionService(
            IUsuarioRepository usuarioRepository,
            IPasswordHasher<Usuario> passwordHasher,
            ITokenService tokenService,
            VeterinariaContext context,
            IEmailService emailService)
        {
            _usuarioRepository = usuarioRepository;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
            _context = context;
            _emailService = emailService;
        }

        // LOGIN: se conserva la lógica existente.
        public async Task<TokenDto?> LoginAsync(LoginDto dto)
        {
            var nombreUsuario = dto.NombreUsuario.Trim();

            var usuario = await _usuarioRepository
                .ObtenerPorNombreUsuarioAsync(nombreUsuario);

            if (usuario is null)
                return null;

            if (usuario.Eliminado || !usuario.Activo)
                return null;

            var resultado = _passwordHasher.VerifyHashedPassword(
                usuario,
                usuario.PasswordHash,
                dto.Password);

            if (resultado == PasswordVerificationResult.Failed)
                return null;

            return _tokenService.GenerarToken(usuario);
        }

        // SOLICITAR RECUPERACIÓN.
        public async Task SolicitarRecuperacionAsync(
            SolicitarRecuperacionDto dto)
        {
            var usuario = await _usuarioRepository
                .ObtenerPorNombreUsuarioAsync(dto.NombreUsuario.Trim());

            if (usuario is null ||
                usuario.Eliminado ||
                !usuario.Activo ||
                !CorreoCoincide(usuario.Correo, dto.Correo))
            {
                return;
            }

            var ahora = DateTime.UtcNow;

            var anteriores = await _context.RecuperacionesContrasena
                .Where(r => r.UsuarioId == usuario.Id && !r.Usado)
                .ToListAsync();

            foreach (var anterior in anteriores)
                anterior.Usado = true;

            var codigo = RandomNumberGenerator
                .GetInt32(0, 1_000_000)
                .ToString("D6");

            var recuperacion = new RecuperacionContrasena
            {
                UsuarioId = usuario.Id,
                CodigoHash = CalcularHash(codigo),
                TokenRecuperacionHash = null,
                ExpiraUtc = ahora.AddMinutes(MinutosCodigo),
                FechaCreacionUtc = ahora,
                Intentos = 0,
                CodigoVerificado = false,
                Usado = false
            };

            _context.RecuperacionesContrasena.Add(recuperacion);
            await _context.SaveChangesAsync();

            var nombreSeguro = HtmlEncoder.Default.Encode(
                usuario.NombreUsuario);

            var mensaje = $"""
                <html>
                <body>
                    <h2>Recuperación de contraseña - San Carlitos</h2>
                    <p>Hola, {nombreSeguro}.</p>
                    <p>Tu código de verificación es:</p>
                    <h1>{codigo}</h1>
                    <p>El código caduca en {MinutosCodigo} minutos.</p>
                    <p>Si no solicitaste esta operación, ignora este mensaje.</p>
                </body>
                </html>
                """;

            try
            {
                await _emailService.EnviarCorreoAsync(
                    usuario.Correo,
                    "Recuperación de contraseña - San Carlitos",
                    mensaje);
            }
            catch
            {
                recuperacion.Usado = true;
                await _context.SaveChangesAsync();
                throw;
            }
        }

        // VERIFICAR CÓDIGO.
        public async Task<string?> VerificarCodigoAsync(
            VerificarCodigoRecuperacionDto dto)
        {
            var usuario = await _usuarioRepository
                .ObtenerPorNombreUsuarioAsync(dto.NombreUsuario.Trim());

            if (usuario is null ||
                usuario.Eliminado ||
                !usuario.Activo ||
                !CorreoCoincide(usuario.Correo, dto.Correo))
            {
                return null;
            }

            var ahora = DateTime.UtcNow;

            var recuperacion = await _context.RecuperacionesContrasena
                .Where(r =>
                    r.UsuarioId == usuario.Id &&
                    !r.Usado &&
                    !r.CodigoVerificado)
                .OrderByDescending(r => r.FechaCreacionUtc)
                .FirstOrDefaultAsync();

            if (recuperacion is null ||
                recuperacion.ExpiraUtc <= ahora ||
                recuperacion.Intentos >= MaxIntentos)
            {
                return null;
            }

            recuperacion.Intentos++;

            if (!HashCoincide(dto.Codigo.Trim(), recuperacion.CodigoHash))
            {
                if (recuperacion.Intentos >= MaxIntentos)
                    recuperacion.Usado = true;

                await _context.SaveChangesAsync();
                return null;
            }

            var token = Convert.ToHexString(
                RandomNumberGenerator.GetBytes(32));

            recuperacion.CodigoVerificado = true;
            recuperacion.TokenRecuperacionHash = CalcularHash(token);
            recuperacion.ExpiraUtc = ahora.AddMinutes(MinutosToken);

            await _context.SaveChangesAsync();

            return token;
        }

        // RESTABLECER CONTRASEÑA.
        public async Task<bool> RestablecerContrasenaAsync(
            RestablecerContrasenaDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.NuevaContrasena) ||
                dto.NuevaContrasena.Length < 8 ||
                dto.NuevaContrasena != dto.ConfirmarContrasena ||
                string.IsNullOrWhiteSpace(dto.TokenRecuperacion))
            {
                return false;
            }

            var usuario = await _usuarioRepository
                .ObtenerPorNombreUsuarioAsync(dto.NombreUsuario.Trim());

            if (usuario is null ||
                usuario.Eliminado ||
                !usuario.Activo ||
                !CorreoCoincide(usuario.Correo, dto.Correo))
            {
                return false;
            }

            var recuperacion = await _context.RecuperacionesContrasena
                .Where(r =>
                    r.UsuarioId == usuario.Id &&
                    r.CodigoVerificado &&
                    !r.Usado &&
                    r.ExpiraUtc > DateTime.UtcNow &&
                    r.TokenRecuperacionHash != null)
                .OrderByDescending(r => r.FechaCreacionUtc)
                .FirstOrDefaultAsync();

            if (recuperacion is null ||
                !HashCoincide(
                    dto.TokenRecuperacion.Trim(),
                    recuperacion.TokenRecuperacionHash!))
            {
                return false;
            }

            usuario.PasswordHash = _passwordHasher.HashPassword(
                usuario,
                dto.NuevaContrasena);

            recuperacion.Usado = true;
            recuperacion.TokenRecuperacionHash = null;

            var otrasSolicitudes =
                await _context.RecuperacionesContrasena
                    .Where(r =>
                        r.UsuarioId == usuario.Id &&
                        r.Id != recuperacion.Id &&
                        !r.Usado)
                    .ToListAsync();

            foreach (var otra in otrasSolicitudes)
                otra.Usado = true;

            await _context.SaveChangesAsync();

            return true;
        }

        private static bool CorreoCoincide(
            string correoUsuario,
            string correoRecibido)
        {
            return string.Equals(
                correoUsuario.Trim(),
                correoRecibido.Trim(),
                StringComparison.OrdinalIgnoreCase);
        }

        private static string CalcularHash(string valor)
        {
            var bytes = SHA256.HashData(
                Encoding.UTF8.GetBytes(valor));

            return Convert.ToHexString(bytes);
        }

        private static bool HashCoincide(
            string valor,
            string hashGuardado)
        {
            var bytesCalculados = Convert.FromHexString(
                CalcularHash(valor));

            var bytesGuardados = Convert.FromHexString(hashGuardado);

            return CryptographicOperations.FixedTimeEquals(
                bytesCalculados,
                bytesGuardados);
        }
    }
}
