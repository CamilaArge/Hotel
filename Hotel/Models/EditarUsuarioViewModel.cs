using System.ComponentModel.DataAnnotations;

namespace Hotel.Models
{
    public class EditarUsuarioViewModel
    {
        public int IdUsuario { get; set; }

        [Display(Name = "Nombre completo")]
        [Required(ErrorMessage = "Debe ingresar el nombre")]
        [StringLength(150)]
        public string Nombre { get; set; } = string.Empty;

        [Display(Name = "Cédula")]
        [Required(ErrorMessage = "Debe ingresar la cédula")]
        [StringLength(20)]
        public string Cedula { get; set; } = string.Empty;

        [Display(Name = "Correo electrónico")]
        [Required(ErrorMessage = "Debe ingresar el correo")]
        [EmailAddress(ErrorMessage = "Ingrese un correo válido")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Teléfono")]
        [Required(ErrorMessage = "Debe ingresar el teléfono")]
        [StringLength(20)]
        public string Telefono { get; set; } = string.Empty;

        [Display(Name = "Dirección")]
        [StringLength(250)]
        public string? Direccion { get; set; }

        [Display(Name = "Rol")]
        [Required(ErrorMessage = "Debe seleccionar un rol")]
        public string Rol { get; set; } = Roles.Cliente;
    }
}
