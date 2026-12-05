using System;
using System.Collections.Generic;
using System.Text;

namespace BL_E_Order_Auto.Shared.Interfaces
{
    public interface IImageUploadService
    {
        Task<string?> UploadImageAsync(Stream fileStream, string fileName, string contentType, string folder = "");
        Task<IEnumerable<string>> ListImagesAsync(string folder = "Products");
    }
}
