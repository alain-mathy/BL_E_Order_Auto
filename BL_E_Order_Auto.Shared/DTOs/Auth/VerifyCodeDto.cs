using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Auth
{
    public class VerifyCodeDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(6, MinimumLength = 6, ErrorMessage = "The verification code must be 6 digits.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "The verification code must contain 6 digits.")]
        public string Code { get; set; } = string.Empty;
    }
}
