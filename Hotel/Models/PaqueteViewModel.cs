using System.ComponentModel.DataAnnotations;
using Hotel.Data.Entidades;

namespace Hotel.Models
{
    public class PaqueteViewModel
    {
        public int IdPaquete { get; set; }

        [Display(Name = "Nombre del paquete")]
        [Required(ErrorMessage = "Debe ingresar el nombre")]
        [StringLength(100)]
        public string Nombre { get; set; } = string.Empty;

        [Display(Name = "Descripción")]
        [StringLength(500)]
        public string? Descripcion { get; set; }

        [Display(Name = "Precio")]
        [Required(ErrorMessage = "Debe ingresar el precio")]
        [Range(0.01, 999999999, ErrorMessage = "El precio debe ser mayor que cero")]
        public decimal Precio { get; set; }

        [Display(Name = "Fecha de inicio")]
        [DataType(DataType.Date)]
        [Required(ErrorMessage = "Debe ingresar la fecha de inicio")]
        public DateTime FechaInicio { get; set; } = DateTime.Today;

        [Display(Name = "Fecha de finalización")]
        [DataType(DataType.Date)]
        [Required(ErrorMessage = "Debe ingresar la fecha de finalización")]
        public DateTime FechaFin { get; set; } = DateTime.Today.AddMonths(1);

        [Display(Name = "Activo")]
        public bool Activo { get; set; } = true;

        public List<int> ServiciosSeleccionados { get; set; } = new();

        public List<ServicioEntidad> ServiciosDisponibles { get; set; } = new();
    }
}