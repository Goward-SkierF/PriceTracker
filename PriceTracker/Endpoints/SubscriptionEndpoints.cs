using Microsoft.EntityFrameworkCore;
using PriceTracker.Data;
using PriceTracker.Models.Dtos;
using PriceTracker.Models.Entities;
using PriceTracker.Services.Parsing;

namespace PriceTracker.Endpoints;

public static class SubscriptionEndpoints
{
    public static void MapSubscriptionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/subscriptions")
                       .WithTags("Subscriptions");

        group.MapPost("/", async (SubscribeRequest request, AppDbContext db, PriceParserContext parserContext) =>
        {
            if (string.IsNullOrWhiteSpace(request.Url) || string.IsNullOrWhiteSpace(request.Email))
            {
                return Results.BadRequest(new { Message = "URL и Email обязательны" });
            }

            if (!request.Email.Contains("@") || !request.Email.Contains("."))
            {
                return Results.BadRequest(new { Message = "Введен некорректный Email" });
            }
            try
            {
                Apartment? apartment = await db.Apartments.FirstOrDefaultAsync(a => a.Url == request.Url);

                if (apartment == null)
                {
                    decimal initialPrice = await parserContext.ParsePriceAsync(request.Url);

                    apartment = new Apartment
                    {
                        Url = request.Url,
                        CurrentPrice = initialPrice,
                        LastCheckedAt = DateTime.UtcNow
                    };

                    db.Apartments.Add(apartment);
                    await db.SaveChangesAsync();
                }

                bool isAlreadySubscribed = await db.Subscriptions
                    .AnyAsync(s => s.ApartmentId == apartment.Id && s.Email == request.Email);

                if (isAlreadySubscribed)
                {
                    return Results.BadRequest(new { Message = "Вы уже подписаны" });
                }

                Subscription subscription = new()
                {
                    ApartmentId = apartment.Id,
                    Apartment = apartment,
                    Email = request.Email
                };

                db.Subscriptions.Add(subscription);
                await db.SaveChangesAsync();

                return Results.Ok(new { Message = "Подписка успешно оформлена" });
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        });

        group.MapDelete("/{email}", async (string email, string apartmentUrl, AppDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(apartmentUrl))
            {
                return Results.BadRequest(new { Message = "Email и URL обязательны" });
            }

            if (!email.Contains("@") || !email.Contains("."))
            {
                return Results.BadRequest(new { Message = "Введен некорректный Email" });
            }

            try
            {
                var subscription = await db.Subscriptions
                    .Include(s => s.Apartment)
                    .FirstOrDefaultAsync(s => s.Email == email && s.Apartment.Url == apartmentUrl);

                if (subscription == null)
                {
                    return Results.NotFound(new { Message = "Подписка не найдена" });
                }

                db.Subscriptions.Remove(subscription);

                await db.SaveChangesAsync();

                return Results.Ok(new { Message = "Вы успешно отписались от уведомлений по " + apartmentUrl});
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        });

        group.MapGet("/user/{email}", async (string email, AppDbContext db) =>
        {
            if (string.IsNullOrWhiteSpace(email) || !email.Contains("@") || !email.Contains("."))
            {
                return Results.BadRequest(new { Message = "Введен некорректный Email" });
            }

            try
            {
                var userPrices = await db.Subscriptions
                    .Include(s => s.Apartment)
                    .Where(s => s.Email == email)
                    .Select(s => new
                    {
                        Url = s.Apartment.Url,
                        Price = s.Apartment.CurrentPrice
                    })
                    .ToListAsync();

                return Results.Ok(userPrices);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        });
    }

}
