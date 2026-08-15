using System.ComponentModel.DataAnnotations;

namespace tienda.Application.DTOs.Usuario
{
    public class RefreshTokenDto
    {
        [Required(ErrorMessage = "El refresh token es requerido.")]
        public string RefreshToken { get; set; } = string.Empty;
    }
}
