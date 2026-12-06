using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BL_E_Order_Auto.Shared.DTOs.Auth
{
    public class SendVerificationCodeDto
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// Purpose of the code: "Register" or "ResetPassword".
        /// </summary>
        [Required]
        public string Purpose { get; set; } = "Register";
    }
}
