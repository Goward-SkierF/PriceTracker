using PriceTracker.Models.Dtos;
using PriceTracker.Models.Entities;
using System.Threading.Channels;

namespace PriceTracker.Services.Queue
{
    public class PriceQueue
    {
        private readonly  Channel<PriceChangedMessage> _channel = Channel.CreateBounded<PriceChangedMessage>(10000);

        public ChannelWriter<PriceChangedMessage> Writer => _channel.Writer;
        public ChannelReader<PriceChangedMessage> Reader => _channel.Reader;
    }

    public record PriceChangedMessage(string Url, decimal NewPrice, IReadOnlyCollection<Subscription> Subscriptions);
}
