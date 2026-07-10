using Microsoft.EntityFrameworkCore;
using PriceTracker.Data;
using PriceTracker.Models.Entities;
using PriceTracker.Services.Parsing;

namespace PriceTracker.Services.BackgroundServices
{
    public class PriceParserWorker(IServiceProvider serviceProvider, ILogger<PriceParserWorker> logger) : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider = serviceProvider;
        private readonly ILogger<PriceParserWorker> _logger = logger;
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
                        .Where(a => a.Subscriptions
                        .Any())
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
                                apartment.CurrentPrice = newPrice;
                                apartment.LastCheckedAt = DateTime.UtcNow;
                                apartment.IsPriceChanged = true;
                            }
                            db.Apartments.Update(apartment);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError("Ошибка парсинга {Url}: {Msg}", apartment.Url, ex.Message);
                        }
                    }
                    await db.SaveChangesAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError("Ошибка в PriceParserWorker: {Msg}", ex.Message);
                }
            }
        }
    }
}
