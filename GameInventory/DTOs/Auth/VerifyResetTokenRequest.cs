using System.ComponentModel.DataAnnotations;

namespace GameInventory.DTOs.Auth
{
    public class VerifyResetTokenRequest
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Token { get; set; } = string.Empty;
    }
}
