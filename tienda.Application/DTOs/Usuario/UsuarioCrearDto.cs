using System.ComponentModel.DataAnnotations;

namespace tienda.Application.DTOs.Usuario
{
    public class UsuarioCrearDto
    {
        [Required(ErrorMessage = "El nombre es requerido.")]
        [MaxLength(75)]
        public string NombreCompleto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es requerido.")]
        [EmailAddress(ErrorMessage = "El correo no es válido.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es requerida.")]
        [MinLength(6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "El teléfono es requerido.")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "El rol es requerido.")]
        [RegularExpression("Admin|Vendedor",
            ErrorMessage = "El rol debe ser Admin o Vendedor.")]
        public string Rol { get; set; } = "Vendedor";
    }
}
