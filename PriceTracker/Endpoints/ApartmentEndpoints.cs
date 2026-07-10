using Microsoft.EntityFrameworkCore;
using PriceTracker.Data;
using PriceTracker.Models.Entities;

namespace PriceTracker.Endpoints
{
    public static class ApartmentEndpoints
    {
        public static void MapApartmentEndpoints(this IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("/api")
                           .WithTags("Prices");

            group.MapGet("/prices", async (AppDbContext db) =>
            {
                try
                {
                    var prices = await db.Subscriptions
                        .Include(s => s.Apartment)
                        .Select(s => new { Url = s.Apartment.Url, Price = s.Apartment.CurrentPrice })
                        .Distinct()
                        .ToListAsync();

                    return Results.Ok(prices);
                }
                catch (Exception ex)
                {
                    return Results.Problem(ex.Message);
                }
            });
            group.MapPut("/prices/test/price", async (string apartmentUrl, decimal newPrice, AppDbContext db) =>
            {
                if (string.IsNullOrWhiteSpace(apartmentUrl) || newPrice <= 0)
                {
                    return Results.BadRequest(new { Message = "URL обязателен, цена должна быть больше 0" });
                }

                try
                {
                    Apartment? apartment = await db.Apartments.FirstOrDefaultAsync(a => a.Url == apartmentUrl);

                    if (apartment == null)
                    {
                        return Results.NotFound(new { Message = "Квартира не найдена в базе данных" });
                    }

                    apartment.CurrentPrice = newPrice;
                    apartment.LastCheckedAt = DateTime.UtcNow;

                    await db.SaveChangesAsync();

                    return Results.Ok(new { Message = $"Цена в БД успешно изменена на {newPrice}" });
                }
                catch (Exception ex)
                {
                    return Results.Problem(ex.Message);
                }
            });
        }

    }
}
