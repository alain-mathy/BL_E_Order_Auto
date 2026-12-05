using BL_E_Order_Auto.Shared.Interfaces;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;

namespace BL_E_Order_Auto.Services
{
    public class ServerCloudinaryImageUploadService : IImageUploadService
    {
        private readonly Cloudinary _cloudinary;
        private readonly string _defaultFolder;

        public ServerCloudinaryImageUploadService(IConfiguration configuration)
        {
            var cloudName = configuration["Cloudinary:CloudName"];
            var apiKey = configuration["Cloudinary:ApiKey"];
            var apiSecret = configuration["Cloudinary:ApiSecret"];
            _defaultFolder = configuration["Cloudinary:UploadFolder"] ?? "Products";

            if (string.IsNullOrWhiteSpace(cloudName) || string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(apiSecret))
            {
                throw new InvalidOperationException("Cloudinary credentials (CloudName, ApiKey, ApiSecret) are missing in appsettings.json.");
            }

            var account = new Account(cloudName, apiKey, apiSecret);
            _cloudinary = new Cloudinary(account);
            _cloudinary.Api.Secure = true;
        }

        public async Task<string?> UploadImageAsync(Stream fileStream, string fileName, string contentType, string folder = "")
        {
            if (fileStream == null)
                return null;

            // Copy to a clean MemoryStream so CloudinaryDotNet can read Position and Length reliably
            using var memoryStream = new MemoryStream();
            await fileStream.CopyToAsync(memoryStream);
            memoryStream.Position = 0;

            if (memoryStream.Length == 0)
                return null;

            var targetFolder = string.IsNullOrWhiteSpace(folder) ? _defaultFolder : folder;

            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(fileName, memoryStream),
                Folder = targetFolder,
                AssetFolder = targetFolder,
                UseFilename = true,
                UniqueFilename = true,
                Overwrite = false
            };

            var uploadResult = await _cloudinary.UploadAsync(uploadParams);

            if (uploadResult.Error != null)
            {
                // Surface the exact Cloudinary error message so you know immediately what failed
                throw new InvalidOperationException($"Cloudinary error: {uploadResult.Error.Message}");
            }

            return uploadResult.SecureUrl?.ToString();
        }

        public async Task<IEnumerable<string>> ListImagesAsync(string folder = "Products")
        {
            var targetFolder = string.IsNullOrWhiteSpace(folder) ? _defaultFolder : folder;

            var listParams = new ListResourcesByAssetFolderParams
            {
                AssetFolder = targetFolder,
                MaxResults = 100
            };

            var result = await _cloudinary.ListResourcesAsync(listParams);

            if (result?.Resources == null || !result.Resources.Any())
            {
                // Fallback to prefix search if Dynamic Folders are not enabled on the Cloudinary account
                var prefixParams = new ListResourcesByPrefixParams
                {
                    Type = "upload",
                    Prefix = $"{targetFolder}/",
                    MaxResults = 100
                };
                result = await _cloudinary.ListResourcesAsync(prefixParams);
            }

            return result?.Resources?
                .Where(r => r.SecureUrl != null)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => r.SecureUrl.ToString())
                ?? Enumerable.Empty<string>();
        }

    }
}
