using System.ComponentModel.DataAnnotations;

namespace Hotel.Models
{
    public class ReporteHabitacionesViewModel
    {
        [Display(Name = "Fecha de consulta")]
        [DataType(DataType.Date)]
        public DateTime FechaConsulta { get; set; } = DateTime.Today;

        public int TotalHabitaciones { get; set; }

        public int HabitacionesOcupadas { get; set; }

        public int HabitacionesDisponibles { get; set; }

        public int HabitacionesInactivas { get; set; }

        public List<HabitacionReporteItem> Habitaciones { get; set; } = new();
    }

    public class HabitacionReporteItem
    {
        public int IdHabitacion { get; set; }

        public string Codigo { get; set; } = string.Empty;

        public string Nombre { get; set; } = string.Empty;

        public decimal PrecioPorNoche { get; set; }

        public string Estado { get; set; } = string.Empty;
    }
}