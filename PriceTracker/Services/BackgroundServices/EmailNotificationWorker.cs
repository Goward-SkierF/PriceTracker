using Microsoft.EntityFrameworkCore;
using PriceTracker.Data;
using PriceTracker.Models.Entities;
using PriceTracker.Services.Email;
using PriceTracker.Services.Parsing;

namespace PriceTracker.Services.BackgroundServices
{
    public class EmailNotificationWorker(IServiceProvider serviceProvider, ILogger<EmailNotificationWorker> logger) : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider = serviceProvider;
        private readonly ILogger<EmailNotificationWorker> _logger = logger;
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Фоновая служба отслеживания EmailNotificationWorker успешно запущена");

            using PeriodicTimer timer = new(TimeSpan.FromSeconds(30));

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    using var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

                    var changedApartments = await db.Apartments
                        .Include(a => a.Subscriptions)
                        .Where(a => a.IsPriceChanged)
                        .ToListAsync(stoppingToken);

                    foreach (Apartment apartment in changedApartments)
                    {
                        foreach (Subscription subscription in apartment.Subscriptions)
                        {
                            try   
                            {
                                string subject = "Внимание! Изменилась цена на квартиру";
                                string body = $"Новая цена: {apartment.CurrentPrice:N2} руб.<br/>Ссылка: {apartment.Url}";

                                await emailSender.SendEmailAsync(subscription.Email, subject, body);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError("Не удалось отправить письмо на {Email}: {Msg}", subscription.Email, ex.Message);
                            }
                        }
                        apartment.IsPriceChanged = false;
                        db.Apartments.Update(apartment);
                    }
                    await db.SaveChangesAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogCritical("Ошибка в EmailNotificationWorker: {Msg}", ex.Message);
                }
            }
        }
    }
}
