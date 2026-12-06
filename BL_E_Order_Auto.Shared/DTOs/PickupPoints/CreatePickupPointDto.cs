using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.PickupPoints
{
    public class CreatePickupPointDto
    {
        [Required(ErrorMessage = "Store name is required.")]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Street address is required.")]
        [MaxLength(200)]
        public string StreetAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "Postal code is required.")]
        [MaxLength(20)]
        public string PostalCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required.")]
        [MaxLength(100)]
        public string City { get; set; } = string.Empty;

        [MaxLength(150)]
        public string? OpeningHours { get; set; } = "Mon-Sat: 08:30 - 20:00";

        public bool IsActive { get; set; } = true;

    }
}
