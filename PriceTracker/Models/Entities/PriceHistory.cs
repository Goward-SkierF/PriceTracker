using System.ComponentModel.DataAnnotations;

namespace PriceTracker.Models.Entities;
public class PriceHistory
{
    public int Id { get; set; }

    public int ApartmentId { get; set; }
    public Apartment Apartment { get; set; } = null!;

    public decimal Price { get; set; }
    public DateTime CheckedAt { get; set; }
}




