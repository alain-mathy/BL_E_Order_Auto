using BL_E_Order_Auto.Data;
using BL_E_Order_Auto.Entities;
using BL_E_Order_Auto.Shared.DTOs.Product;
using BL_E_Order_Auto.Shared.DTOs.Promotion;
using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace BL_E_Order_Auto.Services
{
    public class ServerGeminiIASearchService : IAISearchService
    {
        private readonly AppDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public ServerGeminiIASearchService(
            AppDbContext context,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public async Task<IEnumerable<ProductDto>> SearchProductsWithAiAsync(string query)
        {
            string cleanQuery = (query ?? string.Empty).Trim();
            var now = DateTime.UtcNow;

            var allProducts = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Promotions)
                .Where(p => p.IsAvailable)
                .ToListAsync();

            if (string.IsNullOrWhiteSpace(cleanQuery))
                return allProducts.Select(p => MapToDto(p, now)).ToList();

            string? apiKey = _configuration["GeminiSettings:ApiKey"];
            string model = _configuration["GeminiSettings:Model"] ?? "gemini-2.5-flash";

            // Fallback to multi-word keyword search if API key is not configured
            if (string.IsNullOrWhiteSpace(apiKey))
                return KeywordFallback(allProducts, cleanQuery, now);

            try
            {
                var catalogSummary = allProducts.Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Brand,
                    Category = p.Category?.Name ?? "",
                    p.Description
                });

                string catalogJson = JsonSerializer.Serialize(catalogSummary);

                string prompt =
                    "You are a smart grocery store search assistant for Collect & Go. " +
                    "Given the user search query and the product catalog below, return ONLY a JSON array of matching Product IDs ordered by relevance (e.g. [4, 12, 7]). " +
                    "Understand synonyms, word order variations (e.g. 'red fruit' or 'fruit red' matches strawberries, raspberries, red apples), colors, categories, and meal ideas. " +
                    "If no products match, return []. Do not include markdown or any explanation.\n\n" +
                    $"User Query: \"{cleanQuery}\"\n" +
                    $"Catalog: {catalogJson}";

                var requestBody = new
                {
                    contents = new[]
                    {
                    new
                    {
                        parts = new[] { new { text = prompt } }
                    }
                },
                    generationConfig = new
                    {
                        temperature = 0.1,
                        responseMimeType = "application/json"
                    }
                };

                var client = _httpClientFactory.CreateClient();
                string url = $"https://googleapis.com{model}:generateContent?key={apiKey}";

                using var response = await client.PostAsJsonAsync(url, requestBody);
                if (!response.IsSuccessStatusCode)
                    return KeywordFallback(allProducts, cleanQuery, now);

                string rawJson = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(rawJson);

                string? aiText = doc.RootElement
                    .GetProperty("candidates")[0]
                    .GetProperty("content")
                    .GetProperty("parts")[0]
                    .GetProperty("text")
                    .GetString();

                if (string.IsNullOrWhiteSpace(aiText))
                    return Enumerable.Empty<ProductDto>();

                var matchedIds = JsonSerializer.Deserialize<List<int>>(aiText) ?? new List<int>();
                var productMap = allProducts.ToDictionary(p => p.Id);

                return matchedIds
                    .Where(id => productMap.ContainsKey(id))
                    .Select(id => MapToDto(productMap[id], now))
                    .ToList();
            }
            catch
            {
                return KeywordFallback(allProducts, cleanQuery, now);
            }
        }

        private static List<ProductDto> KeywordFallback(List<Product> products, string query, DateTime now)
        {
            var tokens = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            return products
                .Where(p => tokens.All(t =>
                    p.Name.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrEmpty(p.Brand) && p.Brand.Contains(t, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(p.Description) && p.Description.Contains(t, StringComparison.OrdinalIgnoreCase)) ||
                    (p.Category != null && p.Category.Name.Contains(t, StringComparison.OrdinalIgnoreCase))))
                .Select(p => MapToDto(p, now))
                .ToList();
        }

        private static ProductDto MapToDto(Product product, DateTime now)
        {
            var activePromo = product.Promotions
                .Where(pr => pr.IsActive && pr.StartDate <= now && pr.EndDate >= now)
                .OrderByDescending(pr => pr.DiscountPercentage)
                .FirstOrDefault();

            return new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Brand = product.Brand,
                Description = product.Description,
                ImageUrl = product.ImageUrl,
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.Name ?? string.Empty,
                NutriScore = product.NutriScore,
                VatRate = product.VatRate,
                IsSoldByUnit = product.IsSoldByUnit,
                UnitPrice = product.UnitPrice,
                UnitLabel = product.UnitLabel,
                HasPackOption = product.HasPackOption,
                PackQuantity = product.PackQuantity,
                PackPrice = product.PackPrice,
                PackLabel = product.PackLabel,
                PackStockQuantity = product.PackStockQuantity,
                StockQuantity = product.StockQuantity,
                IsAvailable = product.IsAvailable,
                ActivePromotion = activePromo == null ? null : new PromotionDto
                {
                    Id = activePromo.Id,
                    Title = activePromo.Title,
                    DiscountPercentage = activePromo.DiscountPercentage,
                    StartDate = activePromo.StartDate,
                    EndDate = activePromo.EndDate,
                    IsActive = activePromo.IsActive,
                    ProductId = activePromo.ProductId
                }
            };
        }
    }
}
