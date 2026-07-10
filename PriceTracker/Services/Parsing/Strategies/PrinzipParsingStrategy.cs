using System.Net.Http.Json;

namespace PriceTracker.Services.Parsing.Strategies;

public class PrinzipParsingStrategy(HttpClient httpClient) : IPriceParsingStrategy
{
    private readonly HttpClient _httpClient = httpClient;

    public bool IsApplicable(string url) =>
        url.Contains("prinzip.su", StringComparison.OrdinalIgnoreCase);

    public async Task<decimal> ParsePriceAsync(string url)
    {
        try
        {
            string parsUrl = "https://prinzip.su/api/v1/public/apartments/" + url.Split("/")[^2] + "/";

            ApartmentApiResponseDto? apartmentData = await _httpClient.GetFromJsonAsync<ApartmentApiResponseDto>(parsUrl);

            PricingDto? pricing = apartmentData?.Pricings?.FirstOrDefault();

            if (pricing == null || string.IsNullOrWhiteSpace(pricing.Price))
            {
                throw new Exception("В ответе отсутствует массив цен или поле 'price'");
            }

            if (decimal.TryParse(pricing.Price, System.Globalization.CultureInfo.InvariantCulture, out decimal price))
            {
                if (price <= 0)
                    throw new Exception("Цена квартиры должна быть больше нуля");

                return price;
            }

            throw new Exception("Не удалось преобразовать цену в число");
        }
        catch (Exception ex)
        {
            throw new Exception($"Ошибка JSON-парсинга Prinzip.su ({url}): {ex.Message}", ex);
        }
    }

    private record ApartmentApiResponseDto(List<PricingDto>? Pricings);
    private record PricingDto(string? Price);
}

