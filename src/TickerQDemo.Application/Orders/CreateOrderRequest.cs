using System.ComponentModel.DataAnnotations;

namespace TickerQDemo.Application.Orders;

public sealed record CreateOrderRequest(
    [Required, MinLength(2)] string CustomerName,
    [Required, EmailAddress] string Email,
    [Range(0.01, double.MaxValue)] decimal TotalPrice);
