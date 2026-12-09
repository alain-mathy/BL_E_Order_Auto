using BL_E_Order_Auto.Shared.DTOs.Orders;
using BL_E_Order_Auto.Shared.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Interfaces
{
    public interface IOrderService
    {
        Task<OrderDto?> PlaceOrderAsync(CreateOrderDto dto);
        Task<IEnumerable<OrderDto>> GetMyOrdersAsync();
        Task<IEnumerable<OrderDto>> GetAllOrdersAsync();
        Task<OrderDto?> GetOrderByIdAsync(int id);
        Task<bool> UpdateOrderStatusAsync(int id, OrderStatus status);
        Task<StripeCheckoutSessionResponseDto?> CreateStripeCheckoutSessionAsync(CreateOrderDto dto);
        Task<OrderDto?> ConfirmStripePaymentAsync(string sessionId);
        Task<bool> CancelUnpaidOrderAsync(int orderId);
        Task<byte[]?> GenerateOrderPdfAsync(int orderId);
        Task<bool> SendOrderReceiptByEmailAsync(int orderId);
        Task<ReorderResultDto> ReorderAsync(int orderId);
        Task<bool> CancelMyOrderAsync(int orderId);
        Task<byte[]?> GeneratePickingListPdfAsync(int orderId);
        Task<byte[]?> GenerateDailyPickingListPdfAsync(DateTime date);
        Task<int> MarkDayAsPreparingAsync(DateTime date);
        Task<byte[]?> ExportAccountingCsvAsync(DateTime fromDate, DateTime toDate);

    }
}
