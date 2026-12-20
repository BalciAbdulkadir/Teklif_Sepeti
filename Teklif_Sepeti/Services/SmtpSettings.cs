namespace Teklif_Sepeti.Services
{
    // appsettings.json'daki "SmtpSettings" bölümünü temsil eder.
    // Password asla repoya yazılmaz: User Secrets veya ortam değişkeni kullanılır.
    public class SmtpSettings
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public string SenderEmail { get; set; } = string.Empty;
        public string SenderName { get; set; } = "Teklif Sepeti";
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(Host) &&
            !string.IsNullOrWhiteSpace(SenderEmail) &&
            !string.IsNullOrWhiteSpace(Password);
    }
}
