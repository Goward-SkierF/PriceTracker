using Microsoft.EntityFrameworkCore;
using PriceTracker.Data;
using PriceTracker.Models.Entities;
using PriceTracker.Services.Email;
using PriceTracker.Services.Parsing;
using PriceTracker.Services.Queue;

namespace PriceTracker.Services.BackgroundServices
{
    public class EmailNotificationWorker(IServiceScopeFactory serviceScopeFactory, ILogger<EmailNotificationWorker> logger, PriceQueue priceQueue) : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory = serviceScopeFactory;
        private readonly ILogger<EmailNotificationWorker> _logger = logger;
        private readonly PriceQueue _priceQueue = priceQueue;
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Фоновая служба EmailNotificationWorker успешно запущена");
            try
            {
                await foreach(PriceChangedMessage message in _priceQueue.Reader.ReadAllAsync(stoppingToken))
                {
                    using var scope = _scopeFactory.CreateScope();
                    var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

                    try
                    {
                        try
                        {
                            string subject = "Внимание! Изменилась цена на квартиру";
                            string body = $"Новая цена: {message.NewPrice:N2} руб.<br/>Ссылка: {message.Url}";

                            foreach (var subscriber in message.Subscriptions)
                            {
                                _logger.LogInformation(" Найдено сообщение из очереди! Начинаем отправку на {Email}...", subscriber.Email);

                                
                                await emailSender.SendEmailAsync(subscriber.Email, subject, body);

                                _logger.LogInformation("Письмо на {Email} успешно улетело!", subscriber.Email);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, " Произошла ошибка при отправке писем");
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError("Не удалось отправить письмо {Msg}", ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogCritical("Ошибка в EmailNotificationWorker: {Message}", ex.Message);
            }
            //using PeriodicTimer timer = new(TimeSpan.FromSeconds(30));

            //while (await timer.WaitForNextTickAsync(stoppingToken))
            //{
            //    try
            //    {
            //        using var scope = _serviceProvider.CreateScope();
            //        using var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            //        var emailSender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

            //        var changedApartments = await db.Apartments
            //            .Include(a => a.Subscriptions)
            //            .Where(a => a.IsPriceChanged)
            //            .ToListAsync(stoppingToken);

            //        foreach (Apartment apartment in changedApartments)
            //        {
            //            foreach (Subscription subscription in apartment.Subscriptions)
            //            {
            //                try   
            //                {
            //                    string subject = "Внимание! Изменилась цена на квартиру";
            //                    string body = $"Новая цена: {apartment.CurrentPrice:N2} руб.<br/>Ссылка: {apartment.Url}";

            //                    await emailSender.SendEmailAsync(subscription.Email, subject, body);
            //                }
            //                catch (Exception ex)
            //                {
            //                    _logger.LogError("Не удалось отправить письмо на {Email}: {Msg}", subscription.Email, ex.Message);
            //                }
            //            }
            //            apartment.IsPriceChanged = false;
            //            db.Apartments.Update(apartment);
            //        }
            //        await db.SaveChangesAsync(stoppingToken);
            //    }
            //    catch (Exception ex)
            //    {
            //        _logger.LogCritical("Ошибка в EmailNotificationWorker: {Msg}", ex.Message);
            //    }
            //}
        }
    }
}
