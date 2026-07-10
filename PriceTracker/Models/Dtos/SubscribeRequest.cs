using System.ComponentModel.DataAnnotations;

namespace PriceTracker.Models.Dtos
{
    public record SubscribeRequest(
    [Required] string Url,
    [Required, EmailAddress] string Email);
}

