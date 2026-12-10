using System.ComponentModel.DataAnnotations;

namespace Hotel.Models
{
    public class ReportePagosPendientesViewModel
    {
        [Display(Name = "Fecha inicial")]
        [DataType(DataType.Date)]
        public DateTime FechaInicio { get; set; } = DateTime.Today.AddDays(-30);

        [Display(Name = "Fecha final")]
        [DataType(DataType.Date)]
        public DateTime FechaFin { get; set; } = DateTime.Today.AddMonths(3);

        public List<PagoPendienteItem> Pendientes { get; set; } = new();

        public decimal TotalPendiente { get; set; }

        public int CantidadReservas { get; set; }
    }

    public class PagoPendienteItem
    {
        public int IdReserva { get; set; }

        public string Huesped { get; set; } = string.Empty;

        public string Habitacion { get; set; } = string.Empty;

        public DateTime FechaEntrada { get; set; }

        public DateTime FechaSalida { get; set; }

        public decimal MontoTotal { get; set; }

        public decimal Pagado { get; set; }

        public decimal Saldo { get; set; }
    }
}
