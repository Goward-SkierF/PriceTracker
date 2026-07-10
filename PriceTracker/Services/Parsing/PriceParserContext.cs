using PriceTracker.Services.Parsing.Strategies;

namespace PriceTracker.Services.Parsing
{
    public class PriceParserContext(IEnumerable<IPriceParsingStrategy> strategies)
    {
        private readonly IEnumerable<IPriceParsingStrategy> _strategies = strategies;
        public async Task<decimal> ParsePriceAsync(string url)
        {
            IPriceParsingStrategy? targetStrategy = _strategies
                .FirstOrDefault(s => s.GetType() != typeof(DefaultParsingStrategy) && s.IsApplicable(url));
            if(targetStrategy != null)
            {
                return await targetStrategy.ParsePriceAsync(url);
            }

            IPriceParsingStrategy? defaultStrategy = _strategies
                .FirstOrDefault(s => s.GetType() == typeof(DefaultParsingStrategy));
            if (defaultStrategy != null)
            {
                return await defaultStrategy.ParsePriceAsync(url);
            }

            throw new NotSupportedException($"URL '{url}' не поддерживается");
        }
    }
}

