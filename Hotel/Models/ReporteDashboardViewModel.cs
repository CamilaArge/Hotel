namespace Hotel.Models
{
    public class ReporteDashboardViewModel
    {
        public int ReservasActivas { get; set; }

        public int TotalHabitaciones { get; set; }

        public int HabitacionesOcupadas { get; set; }

        public decimal Ocupacion { get; set; }

        public decimal IngresosMes { get; set; }

        public decimal PagosPendientes { get; set; }

        public List<IngresoMesItem> IngresosPorMes { get; set; } = new();
    }

    public class IngresoMesItem
    {
        public string Mes { get; set; } = string.Empty;

        public decimal Total { get; set; }
    }
}
