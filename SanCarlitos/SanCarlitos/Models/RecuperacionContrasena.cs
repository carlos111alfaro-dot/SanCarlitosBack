namespace SanCarlitos.Models
{
    public sealed class RecuperacionContrasena
    {
        public int Id { get; set; }

        public int UsuarioId { get; set; }

        public string CodigoHash { get; set; } = string.Empty;

        public string? TokenRecuperacionHash { get; set; }

        public DateTime ExpiraUtc { get; set; }

        public DateTime FechaCreacionUtc { get; set; }

        public int Intentos { get; set; }

        public bool CodigoVerificado { get; set; }

        public bool Usado { get; set; }
    }
}