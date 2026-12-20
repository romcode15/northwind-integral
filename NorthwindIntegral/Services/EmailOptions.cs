namespace NorthwindIntegral.Services;

public sealed class EmailOptions
{
    public bool Enabled { get; set; }
    public string SmtpHost { get; set; } = "";
    public int SmtpPort { get; set; } = 587;
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
    public string FromAddress { get; set; } = "";
    public string FromName { get; set; } = "Northwind ESPE";
    public string NotificationRecipient { get; set; } = "";
    public bool AllowUnencryptedLocalhost { get; set; }
    public int PollSeconds { get; set; } = 15;
    public int RetrySeconds { get; set; } = 60;
    public int MaxAttempts { get; set; } = 5;
}
