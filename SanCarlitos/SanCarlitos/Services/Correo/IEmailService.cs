
namespace SanCarlitos.Services.Correo
{
    public interface IEmailService
    {
        Task EnviarCorreoAsync(
            string destinatario,
            string asunto,
            string mensajeHtml);
    }
}
