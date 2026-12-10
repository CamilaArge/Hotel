using System.ComponentModel.DataAnnotations;

namespace Hotel.Models
{
    public class ServicioViewModel
    {
        public int IdServicio { get; set; }

        [Display(Name = "Nombre del servicio")]
        [Required(ErrorMessage = "Debe ingresar el nombre")]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [Display(Name = "Descripción")]
        [StringLength(300)]
        public string? Descripcion { get; set; }
    }
}
