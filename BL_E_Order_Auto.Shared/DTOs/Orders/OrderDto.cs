using BL_E_Order_Auto.Shared.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Orders
{
    public class OrderDto
    {
        public int Id { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        public int UserId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public OrderStatus Status { get; set; }

        public string PickupStoreName { get; set; } = string.Empty;
        public DateTime PickupDate { get; set; }
        public string PickupTimeRange { get; set; } = string.Empty;
        public string? CustomerNotes { get; set; }

        public string? AppliedPromoCode { get; set; }
        public decimal DiscountAmount { get; set; }

        public decimal SubTotalExclVat { get; set; }
        public decimal TotalVat { get; set; }
        public decimal GrandTotalInclVat { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsPaid { get; set; }
        public bool IsHomeDelivery { get; set; }
        public decimal DeliveryFee { get; set; }
        public string? DeliveryAddress { get; set; }

        public List<OrderItemDto> Items { get; set; } = new();
    }
}
