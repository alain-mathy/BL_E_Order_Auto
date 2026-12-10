using BL_E_Order_Auto.Shared.DTOs.Orders;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BL_E_Order_Auto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpPost]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<OrderDto>> PlaceOrder([FromBody] CreateOrderDto dto)
        {
            var order = await _orderService.PlaceOrderAsync(dto);
            if (order is null)
                return BadRequest("Unable to place order. Please verify your cart items, available stock, and pickup date.");

            return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
        }

        [HttpGet("my")]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<IEnumerable<OrderDto>>> GetMyOrders()
        {
            var orders = await _orderService.GetMyOrdersAsync();
            return Ok(orders);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<OrderDto>>> GetAllOrders()
        {
            var orders = await _orderService.GetAllOrdersAsync();
            return Ok(orders);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<OrderDto>> GetById(int id)
        {
            var order = await _orderService.GetOrderByIdAsync(id);
            return order is null ? NotFound() : Ok(order);
        }

        [HttpPut("{id:int}/status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateOrderStatusDto dto)
        {
            bool updated = await _orderService.UpdateOrderStatusAsync(id, dto.Status);
            return updated ? NoContent() : BadRequest("Unable to update order status.");
        }


        [HttpPost("checkout/stripe")]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<StripeCheckoutSessionResponseDto>> CreateStripeCheckout([FromBody] CreateOrderDto dto)
        {
            var session = await _orderService.CreateStripeCheckoutSessionAsync(dto);
            if (session is null)
                return BadRequest("Unable to initiate Stripe payment. Verify your cart and pickup details.");

            return Ok(session);
        }

        [HttpPost("checkout/stripe/confirm")]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<OrderDto>> ConfirmStripePayment([FromQuery] string sessionId)
        {
            var order = await _orderService.ConfirmStripePaymentAsync(sessionId);
            if (order is null)
                return BadRequest("Payment could not be verified.");

            return Ok(order);
        }

        [HttpPost("checkout/stripe/cancel")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> CancelStripePayment([FromQuery] int orderId)
        {
            bool cancelled = await _orderService.CancelUnpaidOrderAsync(orderId);
            return cancelled ? NoContent() : BadRequest("Unable to cancel order.");
        }

        [HttpGet("{id:int}/pdf")]
        public async Task<IActionResult> DownloadPdf(int id)
        {
            var pdfBytes = await _orderService.GenerateOrderPdfAsync(id);
            if (pdfBytes is null)
                return NotFound();

            return File(pdfBytes, "application/pdf", $"Order-{id}.pdf");
        }

        [HttpPost("{id:int}/send-email")]
        public async Task<IActionResult> SendByEmail(int id)
        {
            bool sent = await _orderService.SendOrderReceiptByEmailAsync(id);
            return sent ? Ok() : NotFound();
        }

        [HttpPost("{id:int}/reorder")]
        public async Task<ActionResult<ReorderResultDto>> Reorder(int id)
        {
            var result = await _orderService.ReorderAsync(id);
            return Ok(result);
        }

        [HttpPost("{id:int}/cancel")]
        public async Task<IActionResult> CancelMyOrder(int id)
        {
            bool cancelled = await _orderService.CancelMyOrderAsync(id);
            return cancelled
                ? Ok()
                : BadRequest("This order cannot be cancelled because preparation has already started.");
        }

        [HttpGet("{id:int}/picking-list")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DownloadPickingListPdf(int id)
        {
            var pdfBytes = await _orderService.GeneratePickingListPdfAsync(id);
            if (pdfBytes == null)
                return NotFound();

            return File(pdfBytes, "application/pdf", $"PickingList_Order_{id}.pdf");
        }

        [HttpGet("daily-picking-list")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DownloadDailyPickingListPdf([FromQuery] DateTime date)
        {
            var pdfBytes = await _orderService.GenerateDailyPickingListPdfAsync(date);
            if (pdfBytes == null)
                return NotFound("No pending or preparing orders found for this date.");

            return File(pdfBytes, "application/zip", $"DailyPickingLists_{date:yyyy-MM-dd}.zip");

        }
         
        [HttpPost("mark-day-preparing")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<int>> MarkDayAsPreparing([FromQuery] DateTime date)
        {
            int updatedCount = await _orderService.MarkDayAsPreparingAsync(date);
            return Ok(updatedCount);
        }

        [HttpGet("accounting-export")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ExportAccountingCsv([FromQuery] DateTime from, [FromQuery] DateTime to)
        {
            var csvBytes = await _orderService.ExportAccountingCsvAsync(from, to);
            if (csvBytes == null)
                return Unauthorized();

            return File(csvBytes, "text/csv; charset=utf-8", $"Accounting_Export_{from:yyyy-MM-dd}_to_{to:yyyy-MM-dd}.csv");
        }

    }
}