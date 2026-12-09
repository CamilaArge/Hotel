using System.ComponentModel.DataAnnotations;

namespace Hotel.Models
{
    public class ReporteIngresosViewModel
    {
        [Display(Name = "Fecha inicial")]
        [DataType(DataType.Date)]
        public DateTime FechaInicio { get; set; } = DateTime.Today.AddDays(-30);

        [Display(Name = "Fecha final")]
        [DataType(DataType.Date)]
        public DateTime FechaFin { get; set; } = DateTime.Today;

        public List<IngresoReporteItem> Ingresos { get; set; } = new();

        public decimal TotalIngresos { get; set; }

        public int CantidadPagos { get; set; }
    }

    public class IngresoReporteItem
    {
        public int IdPago { get; set; }

        public int IdReserva { get; set; }

        public string Huesped { get; set; } = string.Empty;

        public decimal Monto { get; set; }

        public DateTime FechaPago { get; set; }

        public string MetodoPago { get; set; } = string.Empty;

        public string Estado { get; set; } = string.Empty;
    }
}