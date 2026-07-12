using Microsoft.EntityFrameworkCore;
using PriceTracker.Data;
using PriceTracker.Models.Entities;
using PriceTracker.Services.Parsing;
using PriceTracker.Services.Queue;
using System.Threading.Channels;

namespace PriceTracker.Services.BackgroundServices
{
    public class PriceParserWorker(IServiceProvider serviceProvider, ILogger<PriceParserWorker> logger, PriceQueue priceQueue) : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider = serviceProvider;
        private readonly ILogger<PriceParserWorker> _logger = logger;
        private readonly PriceQueue _priceQueue = priceQueue;
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Фоновая служба отслеживания PriceParserWorker успешно запущена");

            using PeriodicTimer timer = new(TimeSpan.FromMinutes(1));

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    using var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    PriceParserContext parserContext = scope.ServiceProvider.GetRequiredService<PriceParserContext>();

                    var apartments = await db.Apartments
                        .Include(a => a.Subscriptions)
                        .Where(a => a.Subscriptions.Any())
                        .ToListAsync(stoppingToken);
                    foreach (Apartment apartment in apartments)
                    {
                        try
                        {
                            decimal newPrice = await parserContext.ParsePriceAsync(apartment.Url);
                            decimal roundNewPrice = decimal.Round(newPrice, 2);
                            decimal roundCurrentPrice = decimal.Round(apartment.CurrentPrice, 2);
                            if (roundNewPrice != roundCurrentPrice)
                            {
                                var subscriptionsList = apartment.Subscriptions.ToList();
                                PriceChangedMessage message = new(apartment.Url, newPrice, subscriptionsList);
                                //await _priceQueue.Writer.WriteAsync(message, stoppingToken);
                                
                                await _priceQueue.Writer.WriteAsync(message, stoppingToken);

                                apartment.CurrentPrice = newPrice;
                                apartment.LastCheckedAt = DateTime.UtcNow;
                                apartment.IsPriceChanged = true;

                                db.Apartments.Update(apartment);
                                await db.SaveChangesAsync(stoppingToken);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError("Ошибка парсинга {Url}: {Msg}", apartment.Url, ex.Message);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError("Ошибка в PriceParserWorker: {Msg}", ex.Message);
                }
            }
        }
    }
}
