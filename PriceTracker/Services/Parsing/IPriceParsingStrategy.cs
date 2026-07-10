namespace PriceTracker.Services.Parsing
{
    public interface IPriceParsingStrategy
    {
        bool IsApplicable(string url);

        Task<decimal> ParsePriceAsync(string url);
    }
}
