namespace PriceTracker.Services.Parsing.Strategies;

public class DefaultParsingStrategy : IPriceParsingStrategy
{
    public bool IsApplicable(string url) => true;

    public Task<decimal> ParsePriceAsync(string url)
    {
        return Task.FromResult(0m);
    }
}

