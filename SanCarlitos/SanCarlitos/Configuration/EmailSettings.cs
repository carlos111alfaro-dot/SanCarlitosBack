
namespace SanCarlitos.Configuration
{
    public sealed class EmailSettings
    {
        public const string SectionName = "EmailSettings";

        public string SmtpServer { get; set; } = "smtp.gmail.com";

        public int SmtpPort { get; set; } = 587;

        public string SenderName { get; set; } = "San Carlitos";

        public string SenderEmail { get; set; } = string.Empty;

        public string AppPassword { get; set; } = string.Empty;
    }
}
