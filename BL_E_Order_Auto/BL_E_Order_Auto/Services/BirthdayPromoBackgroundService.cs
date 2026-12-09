using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace BL_E_Order_Auto.Services
{
    public class BirthdayPromoBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<BirthdayPromoBackgroundService> _logger;

        public BirthdayPromoBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<BirthdayPromoBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Short initial delay so the web host finishes starting up
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessTodayBirthdaysAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while processing daily birthday promo emails.");
                }

                // Re-check every 6 hours (LastBirthdayEmailYear guarantees max 1 email per year)
                await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
            }
        }

        private async Task ProcessTodayBirthdaysAsync(CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();

            var today = DateTime.Today;
            int currentYear = today.Year;

            var expiredPromos = await context.PromoCodes
            .Where(pc => pc.IsActive && pc.ValidUntil < DateTime.UtcNow)
            .ToListAsync(stoppingToken);

            foreach (var expired in expiredPromos)
            {
                expired.IsActive = false;
            }

            if (expiredPromos.Any())
            {
                await context.SaveChangesAsync(stoppingToken);
            }

            // Find active customers whose birthday is today and who haven't received this year's email yet
            var birthdayUsers = await context.Users
                .Include(u => u.Role)
                .Where(u => !u.IsDeleted
                            && u.Role.Name == "Customer"
                            && u.DateOfBirth.HasValue
                            && u.DateOfBirth.Value.Month == today.Month
                            && u.DateOfBirth.Value.Day == today.Day
                            && (u.LastBirthdayEmailYear == null || u.LastBirthdayEmailYear < currentYear))
                .ToListAsync(stoppingToken);


            if (!birthdayUsers.Any())
                return;

            foreach (var user in birthdayUsers)
            {
                string uniqueSuffix = Guid.NewGuid().ToString("N")[..5].ToUpperInvariant();
                string promoCode = $"BDAY-{user.Id}-{currentYear}-{uniqueSuffix}";
                DateTime validUntil = DateTime.UtcNow.AddDays(30);

                var promoEntity = new PromoCode
                {
                    Code = promoCode,
                    Description = $"Single-use birthday gift for {user.FirstName} {user.LastName}",
                    DiscountPercentage = 15m, // 15% birthday discount
                    FixedDiscountAmount = 0m,
                    MinimumOrderAmount = 25m, // Minimum 25.00 € order
                    ValidFrom = DateTime.UtcNow,
                    ValidUntil = validUntil,
                    MaxUses = 1, // Strictly usable once
                    CurrentUses = 0,
                    IsActive = true
                };

                context.PromoCodes.Add(promoEntity);
                user.LastBirthdayEmailYear = currentYear;

                await context.SaveChangesAsync(stoppingToken);

                try
                {
                    string subject = $"Happy Birthday {user.FirstName}! Your Collect & Go Gift Inside";
                    string htmlBody = $@"
                    <div style='font-family: Arial, sans-serif; color: #333; max-width: 580px; margin: 0 auto; border: 1px solid #e9ecef; border-radius: 8px; overflow: hidden;'>
                        <div style='background-color: #0d6efd; color: #ffffff; padding: 24px; text-align: center;'>
                            <h1 style='margin: 0; font-size: 24px;'>Happy Birthday, {user.FirstName}!</h1>
                            <p style='margin: 8px 0 0; font-size: 14px;'>Celebrate your special day with Collect &amp; Go</p>
                        </div>
                        <div style='padding: 24px;'>
                            <p>Hello <strong>{user.FirstName}</strong>,</p>
                            <p>The entire <strong>Collect &amp; Go</strong> team wishes you a wonderful birthday! To celebrate, here is your personal single-use promo code giving you <strong>15% OFF</strong> your next order (from 25.00 €):</p>
                            <div style='background-color: #f8f9fa; border: 2px dashed #0d6efd; border-radius: 6px; padding: 16px; text-align: center; margin: 20px 0;'>
                                <span style='font-size: 22px; font-weight: bold; letter-spacing: 2px; color: #0d6efd;'>{promoCode}</span>
                            </div>
                            <p style='font-size: 13px; color: #6c757d;'>
                                • Valid for <strong>1 use only</strong><br/>
                                • Valid until <strong>{validUntil:MMM dd, yyyy}</strong><br/>
                                • Enter this code during checkout before payment
                            </p>
                            <p style='margin-top: 24px;'>See you soon,<br/><strong>The Collect &amp; Go Team</strong></p>
                        </div>
                    </div>";

                    await emailService.SendEmailWithAttachmentAsync(
                        user.Email,
                        $"{user.FirstName} {user.LastName}",
                        subject,
                        htmlBody);

                    _logger.LogInformation("Birthday promo code {Code} sent to {Email}.", promoCode, user.Email);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Promo code {Code} created, but failed to send birthday email to {Email}.", promoCode, user.Email);
                }
            }
        }
    }
}
