
using SanCarlitos.Dtos.Autenticacion;

namespace SanCarlitos.Services.Autenticacion
{
    public interface IAutenticacionService
    {
        Task<TokenDto?> LoginAsync(LoginDto dto);

        Task SolicitarRecuperacionAsync(
            SolicitarRecuperacionDto dto);

        Task<string?> VerificarCodigoAsync(
            VerificarCodigoRecuperacionDto dto);

        Task<bool> RestablecerContrasenaAsync(
            RestablecerContrasenaDto dto);
    }
}
