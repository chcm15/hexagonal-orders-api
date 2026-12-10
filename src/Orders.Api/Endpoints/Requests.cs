using System.ComponentModel.DataAnnotations;
using DomainOrder = Orders.Domain.Order;
using DomainOrderItem = Orders.Domain.OrderItem;
using DomainQuantity = Orders.Domain.Quantity;
using DomainSku = Orders.Domain.Sku;

namespace Orders.Api.Endpoints;

// Shape validation at the edge (400). Business rules stay in the domain (409 or 422).
// Limits come from the domain constants, so both sides agree.

public sealed record CreateOrderRequest(
    [Required(ErrorMessage = "Informe o cliente.")]
    Guid? CustomerId);

public sealed record AddItemRequest(
    [Required(ErrorMessage = "Informe o SKU.")]
    [RegularExpression(DomainSku.Pattern, ErrorMessage = "SKU deve ter de 3 a 32 caracteres, entre letras, números e hífen.")]
    string? Sku,

    [Required(ErrorMessage = "Informe a descrição.")]
    [StringLength(DomainOrderItem.MaxDescriptionLength, ErrorMessage = "Descrição tem no máximo {1} caracteres.")]
    string? Description,

    [Required(ErrorMessage = "Informe o preço unitário em centavos.")]
    [Range(0, int.MaxValue, ErrorMessage = "Preço unitário em centavos não pode ser negativo.")]
    int? UnitPriceCents,

    [Range(DomainQuantity.Min, DomainQuantity.Max, ErrorMessage = "Quantidade deve ficar entre {1} e {2}.")]
    int Quantity);

public sealed record CancelOrderRequest(
    [Required(ErrorMessage = "Informe o motivo do cancelamento.")]
    [StringLength(DomainOrder.MaxCancellationReasonLength, ErrorMessage = "Motivo tem no máximo {1} caracteres.")]
    string? Reason);
