using System.ComponentModel.DataAnnotations;

namespace PriceTracker.Models.Entities;

public class Apartment
{
    public int Id { get; set; }
    [Required]
    public string Url { get; set; } = string.Empty;
    public decimal CurrentPrice { get; set; }
    public DateTime LastCheckedAt { get; set; }
    public ICollection<Subscription> Subscriptions { get; set; } = [];
    public ICollection<PriceHistory> PriceHistory { get; set; } = [];
    public bool IsPriceChanged { get; set; } = false;
}

