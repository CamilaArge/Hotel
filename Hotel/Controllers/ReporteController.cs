using Hotel.Data;
using Hotel.Data.Entidades;
using Hotel.Models;
using Hotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Controllers
{
    [Authorize(Roles = Roles.Administrador)]
    public class ReporteController : Controller
    {
        private readonly HotelContext _contexto;
        private readonly FechaService _fechaService;
        private readonly ExportacionService _exportacionService;

        public ReporteController(
            HotelContext contexto,
            FechaService fechaService,
            ExportacionService exportacionService)
        {
            _contexto = contexto;
            _fechaService = fechaService;
            _exportacionService = exportacionService;
        }

        public async Task<IActionResult> Dashboard()
        {
            DateTime hoy = _fechaService.ObtenerFechaActual().Date;
            DateTime inicioMes = new DateTime(hoy.Year, hoy.Month, 1);

            var modelo = new ReporteDashboardViewModel();

            modelo.ReservasActivas = await _contexto.Reservas
                .CountAsync(r => r.Estado && r.FechaSalida > hoy);

            modelo.TotalHabitaciones = await _contexto.Habitaciones.CountAsync();

            modelo.HabitacionesOcupadas = await _contexto.Reservas
                .Where(r => r.Estado && r.FechaEntrada <= hoy && r.FechaSalida > hoy)
                .Select(r => r.IdHabitacion)
                .Distinct()
                .CountAsync();

            modelo.Ocupacion = modelo.TotalHabitaciones == 0
                ? 0
                : Math.Round((decimal)modelo.HabitacionesOcupadas * 100 / modelo.TotalHabitaciones, 1);

            modelo.IngresosMes = await SumarIngresos(inicioMes, inicioMes.AddMonths(1));

            var pendientes = await ConsultarPagosPendientes(null, null);
            modelo.PagosPendientes = pendientes.Sum(p => p.Saldo);

            for (int i = 3; i >= 0; i--)
            {
                DateTime desde = inicioMes.AddMonths(-i);

                modelo.IngresosPorMes.Add(new IngresoMesItem
                {
                    Mes = desde.ToString("MM/yyyy"),
                    Total = await SumarIngresos(desde, desde.AddMonths(1))
                });
            }

            return View(modelo);
        }

        public IActionResult Index()
        {
            var modelo = new ReporteReservasViewModel();

            return View(modelo);
        }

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

            var reservas = await ConsultarReservas(model.FechaInicio, model.FechaFin);

            model.Reservas = reservas;
            model.CantidadReservas = reservas.Count;
            model.TotalReservas = reservas.Sum(r => r.MontoTotal);

            return View("Index", model);
        }

        public async Task<IActionResult> ExportarReservas(DateTime fechaInicio, DateTime fechaFin, string formato)
        {
            if (fechaInicio.Date > fechaFin.Date)
            {
                return RedirectToAction(nameof(Index));
            }

            var reservas = await ConsultarReservas(fechaInicio, fechaFin);

            string[] encabezados =
            {
                "N.º Reserva", "Huésped", "Habitación", "Entrada",
                "Salida", "Monto", "Pagado", "Saldo", "Estado"
            };

            var filas = reservas.Select(r => new[]
            {
                r.IdReserva.ToString(),
                r.Huesped,
                r.Habitacion,
                r.FechaEntrada.ToString("dd/MM/yyyy"),
                r.FechaSalida.ToString("dd/MM/yyyy"),
                r.MontoTotal.Colones(),
                r.Pagado.Colones(),
                r.Saldo.Colones(),
                r.Estado ? "Activa" : "Cancelada"
            }).ToList();

            return Descargar(formato, "reporte_reservas", "Reporte de reservas", encabezados, filas);
        }

        public IActionResult Ingresos()
        {
            return View(new ReporteIngresosViewModel());
        }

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

            var ingresos = await ConsultarIngresos(model.FechaInicio, model.FechaFin);

            model.Ingresos = ingresos;
            model.CantidadPagos = ingresos.Count;
            model.TotalIngresos = ingresos.Sum(p => p.Monto);

            return View(model);
        }

        public async Task<IActionResult> ExportarIngresos(DateTime fechaInicio, DateTime fechaFin, string formato)
        {
            if (fechaInicio.Date > fechaFin.Date)
            {
                return RedirectToAction(nameof(Ingresos));
            }

            var ingresos = await ConsultarIngresos(fechaInicio, fechaFin);

            string[] encabezados =
            {
                "N.º Pago", "N.º Reserva", "Huésped",
                "Fecha de pago", "Método de pago", "Monto", "Estado"
            };

            var filas = ingresos.Select(i => new[]
            {
                i.IdPago.ToString(),
                i.IdReserva.ToString(),
                i.Huesped,
                i.FechaPago.ToString("dd/MM/yyyy"),
                i.MetodoPago,
                i.Monto.Colones(),
                i.Estado
            }).ToList();

            return Descargar(formato, "reporte_ingresos", "Reporte de ingresos", encabezados, filas);
        }

        public IActionResult PagosPendientes()
        {
            return View(new ReportePagosPendientesViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PagosPendientes(ReportePagosPendientesViewModel model)
        {
            if (model.FechaInicio.Date > model.FechaFin.Date)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La fecha inicial no puede ser posterior a la fecha final.");

                return View(model);
            }

            var pendientes = await ConsultarPagosPendientes(
                model.FechaInicio.Date,
                model.FechaFin.Date.AddDays(1));

            model.Pendientes = pendientes;
            model.CantidadReservas = pendientes.Count;
            model.TotalPendiente = pendientes.Sum(p => p.Saldo);

            return View(model);
        }

        public async Task<IActionResult> ExportarPagosPendientes(DateTime fechaInicio, DateTime fechaFin, string formato)
        {
            if (fechaInicio.Date > fechaFin.Date)
            {
                return RedirectToAction(nameof(PagosPendientes));
            }

            var pendientes = await ConsultarPagosPendientes(
                fechaInicio.Date,
                fechaFin.Date.AddDays(1));

            string[] encabezados =
            {
                "N.º Reserva", "Huésped", "Habitación", "Entrada",
                "Salida", "Monto", "Pagado", "Saldo"
            };

            var filas = pendientes.Select(p => new[]
            {
                p.IdReserva.ToString(),
                p.Huesped,
                p.Habitacion,
                p.FechaEntrada.ToString("dd/MM/yyyy"),
                p.FechaSalida.ToString("dd/MM/yyyy"),
                p.MontoTotal.Colones(),
                p.Pagado.Colones(),
                p.Saldo.Colones()
            }).ToList();

            return Descargar(formato, "reporte_pagos_pendientes", "Reporte de pagos pendientes", encabezados, filas);
        }

        public async Task<IActionResult> Habitaciones()
        {
            var modelo = new ReporteHabitacionesViewModel();

            await CargarReporteHabitaciones(modelo);

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Habitaciones(ReporteHabitacionesViewModel model)
        {
            await CargarReporteHabitaciones(model);

            return View(model);
        }

        public async Task<IActionResult> ExportarHabitaciones(DateTime fecha, string formato)
        {
            var modelo = new ReporteHabitacionesViewModel { FechaConsulta = fecha };

            await CargarReporteHabitaciones(modelo);

            string[] encabezados = { "Código", "Habitación", "Precio por noche", "Estado" };

            var filas = modelo.Habitaciones.Select(h => new[]
            {
                h.Codigo,
                h.Nombre,
                h.PrecioPorNoche.Colones(),
                h.Estado
            }).ToList();

            return Descargar(
                formato,
                "reporte_habitaciones",
                "Reporte de habitaciones al " + fecha.ToString("dd/MM/yyyy"),
                encabezados,
                filas);
        }

        private IActionResult Descargar(string formato, string nombre, string titulo, string[] encabezados, List<string[]> filas)
        {
            if (formato == "excel")
            {
                byte[] excel = _exportacionService.GenerarExcel(titulo, encabezados, filas);

                return File(
                    excel,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    nombre + ".xlsx");
            }

            byte[] pdf = _exportacionService.GenerarPdf(titulo, encabezados, filas);

            return File(pdf, "application/pdf", nombre + ".pdf");
        }

        private async Task<Dictionary<int, decimal>> ObtenerPagadoPorReserva()
        {
            return await _contexto.Pagos
                .AsNoTracking()
                .Where(p => p.Estado == EstadosPago.Aplicado)
                .GroupBy(p => p.IdReserva)
                .Select(g => new { IdReserva = g.Key, Total = g.Sum(p => p.Monto) })
                .ToDictionaryAsync(x => x.IdReserva, x => x.Total);
        }

        private async Task<decimal> SumarIngresos(DateTime desde, DateTime hasta)
        {
            return await _contexto.Pagos
                .Where(p => p.Estado == EstadosPago.Aplicado
                    && p.FechaPago >= desde
                    && p.FechaPago < hasta)
                .SumAsync(p => (decimal?)p.Monto) ?? 0m;
        }

        private async Task<List<ReservaReporteItem>> ConsultarReservas(DateTime inicio, DateTime fin)
        {
            var fechaInicio = inicio.Date;
            var fechaFin = fin.Date.AddDays(1);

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

            var pagado = await ObtenerPagadoPorReserva();

            foreach (var reserva in reservas)
            {
                reserva.Pagado = pagado.TryGetValue(reserva.IdReserva, out decimal total) ? total : 0m;
                reserva.Saldo = reserva.Estado ? Math.Max(0m, reserva.MontoTotal - reserva.Pagado) : 0m;
            }

            return reservas;
        }

        private async Task<List<IngresoReporteItem>> ConsultarIngresos(DateTime inicio, DateTime fin)
        {
            var fechaInicio = inicio.Date;
            var fechaFin = fin.Date.AddDays(1);

            return await (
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
        }
        
        private async Task<List<PagoPendienteItem>> ConsultarPagosPendientes(DateTime? desde, DateTime? hasta)
        {
            IQueryable<ReservaEntidad> consulta = _contexto.Reservas
                .AsNoTracking()
                .Where(r => r.Estado);

            if (desde.HasValue)
            {
                consulta = consulta.Where(r => r.FechaEntrada >= desde.Value);
            }

            if (hasta.HasValue)
            {
                consulta = consulta.Where(r => r.FechaEntrada < hasta.Value);
            }

            var reservas = await (
                from r in consulta
                join u in _contexto.Usuarios
                    on r.IdUsuario equals u.IdUsuario
                join h in _contexto.Habitaciones
                    on r.IdHabitacion equals h.IdHabitacion
                orderby r.FechaEntrada
                select new PagoPendienteItem
                {
                    IdReserva = r.IdReserva,
                    Huesped = u.Nombre,
                    Habitacion = h.Nombre,
                    FechaEntrada = r.FechaEntrada,
                    FechaSalida = r.FechaSalida,
                    MontoTotal = r.MontoTotal
                }
            ).ToListAsync();

            var pagado = await ObtenerPagadoPorReserva();

            foreach (var reserva in reservas)
            {
                reserva.Pagado = pagado.TryGetValue(reserva.IdReserva, out decimal total) ? total : 0m;
                reserva.Saldo = reserva.MontoTotal - reserva.Pagado;
            }

            return reservas.Where(r => r.Saldo > 0).ToList();
        }

        private async Task CargarReporteHabitaciones(ReporteHabitacionesViewModel model)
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
