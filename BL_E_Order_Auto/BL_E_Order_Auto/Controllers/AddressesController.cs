using BL_E_Order_Auto.Shared.DTOs.Address;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace BL_E_Order_Auto.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AddressesController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public AddressesController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet("address-proxy")]
        public async Task<IActionResult> ProxyAddressSearch([FromQuery] string query)
        {
            string cleanQuery = (query ?? "").Trim();
            if (string.IsNullOrEmpty(cleanQuery) || cleanQuery.Length < 3)
            {
                return Ok(new List<ProxyAddressItem>());
            }

            try
            {
                using var client = _httpClientFactory.CreateClient();

                // Reconstruct the web request structure using a formal UriBuilder architecture
                var builder = new UriBuilder("https", "photon.komoot.io")
                {
                    Path = "api/",
                    Query = $"q={Uri.EscapeDataString(cleanQuery)}&limit=8"
                };

                using var request = new HttpRequestMessage(HttpMethod.Get, builder.Uri);

                request.Headers.UserAgent.Clear();
                request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
                request.Headers.Add("Accept", "application/json");

                using var response = await client.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    return Ok(new List<ProxyAddressItem> {
                    new ProxyAddressItem { FullDisplayName = $"⚠️ Remote Server Error: {response.StatusCode} (Photon Rejected Call)" }
                });
                }

                string rawJsonString = await response.Content.ReadAsStringAsync();

                if (string.IsNullOrEmpty(rawJsonString))
                {
                    return Ok(new List<ProxyAddressItem>());
                }

                using var doc = JsonDocument.Parse(rawJsonString);
                var resultList = new List<ProxyAddressItem>();

                if (doc.RootElement.TryGetProperty("features", out var features) && features.ValueKind == JsonValueKind.Array)
                {
                    foreach (var feature in features.EnumerateArray())
                    {
                        if (!feature.TryGetProperty("properties", out var properties)) continue;

                        string street = properties.TryGetProperty("street", out var st) && st.ValueKind == JsonValueKind.String ? st.GetString() ?? "" : "";
                        string name = properties.TryGetProperty("name", out var nm) && nm.ValueKind == JsonValueKind.String ? nm.GetString() ?? "" : "";

                        string city = properties.TryGetProperty("city", out var ct) && ct.ValueKind == JsonValueKind.String ? ct.GetString() ?? "" : "";
                        if (string.IsNullOrEmpty(city)) city = properties.TryGetProperty("town", out var tw) && tw.ValueKind == JsonValueKind.String ? tw.GetString() ?? "" : "";
                        if (string.IsNullOrEmpty(city)) city = properties.TryGetProperty("district", out var ds) && ds.ValueKind == JsonValueKind.String ? ds.GetString() ?? "" : "";

                        string postCode = properties.TryGetProperty("postcode", out var pc) ? (pc.ValueKind == JsonValueKind.String ? pc.GetString() ?? "" : pc.GetRawText()) : "";
                        string country = properties.TryGetProperty("country", out var co) && co.ValueKind == JsonValueKind.String ? co.GetString() ?? "" : "";
                        string houseNumber = properties.TryGetProperty("housenumber", out var hn) && hn.ValueKind == JsonValueKind.String ? hn.GetString() ?? "" : "";

                        if (string.IsNullOrEmpty(street))
                        {
                            street = name;
                        }

                        var segments = new List<string>();
                        if (!string.IsNullOrEmpty(street)) segments.Add(street);
                        if (!string.IsNullOrEmpty(houseNumber)) segments.Add(houseNumber);
                        if (!string.IsNullOrEmpty(postCode) || !string.IsNullOrEmpty(city)) segments.Add($"{postCode} {city}".Trim());
                        if (!string.IsNullOrEmpty(country)) segments.Add(country);

                        string fullDisplayName = string.Join(", ", segments);

                        if (string.IsNullOrWhiteSpace(fullDisplayName) && !string.IsNullOrEmpty(name))
                        {
                            fullDisplayName = name;
                            street = name;
                        }

                        if (!string.IsNullOrWhiteSpace(fullDisplayName))
                        {
                            resultList.Add(new ProxyAddressItem
                            {
                                Street = street,
                                HouseNumber = houseNumber,
                                PostalCode = postCode,
                                City = city,
                                FullDisplayName = fullDisplayName
                            });
                        }
                    }
                }

                return Ok(resultList);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PROXY ERROR] -> {ex.Message}");
                return Ok(new List<ProxyAddressItem>
            {
                new ProxyAddressItem { FullDisplayName = $"⚠️ Internal Server Crash: {ex.Message}" }
            });
            }
        }
    }
}
