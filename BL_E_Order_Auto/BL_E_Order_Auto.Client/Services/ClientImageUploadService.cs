using BL_E_Order_Auto.Shared.Interfaces;
using Microsoft.AspNetCore.Components.Forms;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace BL_E_Order_Auto.Client.Services
{
    public class ClientCloudinaryImageUploadService : IImageUploadService
    {
        private readonly HttpClient _httpClient;

        public ClientCloudinaryImageUploadService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<IEnumerable<string>> ListImagesAsync(string folder = "Products")
        {
            var url = string.IsNullOrWhiteSpace(folder)
                ? "api/images"
                : $"api/images?folder={Uri.EscapeDataString(folder)}";

            return await _httpClient.GetFromJsonAsync<IEnumerable<string>>(url)
                   ?? Enumerable.Empty<string>();
        }


        public async Task<string?> UploadImageAsync(Stream fileStream, string fileName, string contentType, string folder = "")
        {
            using var content = new MultipartFormDataContent();
            var streamContent = new StreamContent(fileStream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);

            content.Add(streamContent, "file", fileName);

            var url = string.IsNullOrWhiteSpace(folder)
                ? "api/images/upload"
                : $"api/images/upload?folder={Uri.EscapeDataString(folder)}";

            var response = await _httpClient.PostAsync(url, content);
            if (!response.IsSuccessStatusCode)
                return null;

            var uploadedUrl = await response.Content.ReadAsStringAsync();
            return uploadedUrl.Trim('"');
        }
    }
}
