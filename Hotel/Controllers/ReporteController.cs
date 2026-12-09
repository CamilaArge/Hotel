using Hotel.Data;
using Hotel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Controllers
{
    [Authorize(Roles = Roles.Personal)]
    public class ReporteController : Controller
    {
        private readonly HotelContext _contexto;

        public ReporteController(HotelContext contexto)
        {
            _contexto = contexto;
        }

        // GET: Reporte/Index
        public IActionResult Index()
        {
            var modelo = new ReporteReservasViewModel();

            return View(modelo);
        }

        // POST: Reporte/Reservas
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reservas(ReporteReservasViewModel model)
        {
            if (model.FechaInicio.Date > model.FechaFin.Date)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La fecha inicial no puede ser posterior a la fecha final.");

                return View("Index", model);
            }

            var fechaInicio = model.FechaInicio.Date;
            var fechaFin = model.FechaFin.Date.AddDays(1);

            var reservas = await (
                from r in _contexto.Reservas.AsNoTracking()
                join u in _contexto.Usuarios
                    on r.IdUsuario equals u.IdUsuario
                join h in _contexto.Habitaciones
                    on r.IdHabitacion equals h.IdHabitacion
                where r.FechaEntrada >= fechaInicio
                    && r.FechaEntrada < fechaFin
                orderby r.FechaEntrada descending
                select new ReservaReporteItem
                {
                    IdReserva = r.IdReserva,
                    Huesped = u.Nombre,
                    Habitacion = h.Nombre,
                    FechaEntrada = r.FechaEntrada,
                    FechaSalida = r.FechaSalida,
                    MontoTotal = r.MontoTotal,
                    Estado = r.Estado
                }
            ).ToListAsync();

            model.Reservas = reservas;
            model.CantidadReservas = reservas.Count;
            model.TotalReservas = reservas.Sum(r => r.MontoTotal);

            return View("Index", model);
        }

        // GET: Reporte/Ingresos
        public IActionResult Ingresos()
        {
            return View(new ReporteIngresosViewModel());
        }

        // POST: Reporte/Ingresos
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ingresos(ReporteIngresosViewModel model)
        {
            if (model.FechaInicio.Date > model.FechaFin.Date)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La fecha inicial no puede ser posterior a la fecha final.");

                return View(model);
            }

            var fechaInicio = model.FechaInicio.Date;
            var fechaFin = model.FechaFin.Date.AddDays(1);

            var ingresos = await (
                from p in _contexto.Pagos.AsNoTracking()
                join r in _contexto.Reservas
                    on p.IdReserva equals r.IdReserva
                join u in _contexto.Usuarios
                    on r.IdUsuario equals u.IdUsuario
                where p.FechaPago >= fechaInicio
                    && p.FechaPago < fechaFin
                    && p.Estado == EstadosPago.Aplicado
                orderby p.FechaPago descending
                select new IngresoReporteItem
                {
                    IdPago = p.IdPago,
                    IdReserva = p.IdReserva,
                    Huesped = u.Nombre,
                    Monto = p.Monto,
                    FechaPago = p.FechaPago,
                    MetodoPago = p.MetodoPago,
                    Estado = p.Estado
                }
            ).ToListAsync();

            model.Ingresos = ingresos;
            model.CantidadPagos = ingresos.Count;
            model.TotalIngresos = ingresos.Sum(p => p.Monto);

            return View(model);
        }

        // GET: Reporte/Habitaciones
        public async Task<IActionResult> Habitaciones()
        {
            var modelo = new ReporteHabitacionesViewModel();

            await CargarReporteHabitaciones(modelo);

            return View(modelo);
        }

        // POST: Reporte/Habitaciones
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Habitaciones(
            ReporteHabitacionesViewModel model)
        {
            await CargarReporteHabitaciones(model);

            return View(model);
        }

        // Cargar información de las habitaciones
        private async Task CargarReporteHabitaciones(
            ReporteHabitacionesViewModel model)
        {
            var fecha = model.FechaConsulta.Date;

            var habitaciones = await (
                from h in _contexto.Habitaciones.AsNoTracking()
                orderby h.Codigo
                select new HabitacionReporteItem
                {
                    IdHabitacion = h.IdHabitacion,
                    Codigo = h.Codigo,
                    Nombre = h.Nombre,
                    PrecioPorNoche = h.PrecioPorNoche,

                    Estado = !h.Estado
                        ? "Mantenimiento"
                        : _contexto.Reservas.Any(r =>
                            r.IdHabitacion == h.IdHabitacion &&
                            r.Estado &&
                            r.FechaEntrada <= fecha &&
                            r.FechaSalida > fecha)
                                ? "Ocupada"
                                : "Disponible"
                }
            ).ToListAsync();

            model.Habitaciones = habitaciones;

            model.TotalHabitaciones = habitaciones.Count;

            model.HabitacionesOcupadas = habitaciones.Count(
                h => h.Estado == "Ocupada");

            model.HabitacionesDisponibles = habitaciones.Count(
                h => h.Estado == "Disponible");

            model.HabitacionesInactivas = habitaciones.Count(
                h => h.Estado == "Mantenimiento");
        }
    }
}