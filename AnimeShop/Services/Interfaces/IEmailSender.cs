namespace AnimeShop.Services.Interfaces;

public interface IEmailSender
{
    Task SendPasswordResetEmailAsync(
        string email,
        string resetLink);
}
