using Hotel.Data;
using Hotel.Data.Entidades;
using Hotel.Models;
using Hotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Controllers
{
    [Authorize]
    public class PaqueteController : Controller
    {
        private readonly HotelContext _contexto;
        private readonly FechaService _fechaService;

        public PaqueteController(HotelContext contexto, FechaService fechaService)
        {
            _contexto = contexto;
            _fechaService = fechaService;
        }

        public async Task<IActionResult> Index()
        {
            IQueryable<PaqueteEntidad> consulta = _contexto.Paquetes.AsNoTracking();

            if (!User.IsInRole(Roles.Administrador) && !User.IsInRole(Roles.Recepcionista))
            {
                DateTime hoy = _fechaService.ObtenerFechaActual().Date;
                consulta = consulta.Where(p => p.Activo && p.FechaFin >= hoy);
            }

            var paquetes = await consulta
                .OrderBy(p => p.Nombre)
                .ToListAsync();

            var servicios = await (
                from ps in _contexto.PaqueteServicios.AsNoTracking()
                join s in _contexto.Servicios on ps.IdServicio equals s.IdServicio
                orderby s.Nombre
                select new { ps.IdPaquete, s.Nombre }
            ).ToListAsync();

            ViewBag.Servicios = servicios
                .GroupBy(x => x.IdPaquete)
                .ToDictionary(g => g.Key, g => string.Join(", ", g.Select(x => x.Nombre)));

            return View(paquetes);
        }

        [Authorize(Roles = Roles.Administrador)]
        public async Task<IActionResult> Crear()
        {
            var model = new PaqueteViewModel();

            await CargarServicios(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Administrador)]
        public async Task<IActionResult> Crear(PaqueteViewModel model)
        {
            if (model.FechaFin < model.FechaInicio)
            {
                ModelState.AddModelError(
                    nameof(model.FechaFin),
                    "La fecha de finalización no puede ser anterior a la fecha de inicio.");
            }

            if (!ModelState.IsValid)
            {
                await CargarServicios(model);
                return View(model);
            }

            var paquete = new PaqueteEntidad
            {
                Nombre = model.Nombre.Trim(),
                Descripcion = model.Descripcion?.Trim(),
                Precio = model.Precio,
                FechaInicio = model.FechaInicio,
                FechaFin = model.FechaFin,
                Activo = model.Activo
            };

            _contexto.Paquetes.Add(paquete);

            await _contexto.SaveChangesAsync();

            await GuardarServicios(paquete.IdPaquete, model.ServiciosSeleccionados);

            TempData["Mensaje"] = "El paquete se registró correctamente.";

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = Roles.Administrador)]
        public async Task<IActionResult> Editar(int id)
        {
            var paquete = await _contexto.Paquetes
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.IdPaquete == id);

            if (paquete == null)
            {
                return NotFound();
            }

            var model = new PaqueteViewModel
            {
                IdPaquete = paquete.IdPaquete,
                Nombre = paquete.Nombre,
                Descripcion = paquete.Descripcion,
                Precio = paquete.Precio,
                FechaInicio = paquete.FechaInicio,
                FechaFin = paquete.FechaFin,
                Activo = paquete.Activo,
                ServiciosSeleccionados = await _contexto.PaqueteServicios
                    .AsNoTracking()
                    .Where(ps => ps.IdPaquete == id)
                    .Select(ps => ps.IdServicio)
                    .ToListAsync()
            };

            await CargarServicios(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Administrador)]
        public async Task<IActionResult> Editar(PaqueteViewModel model)
        {
            if (model.FechaFin < model.FechaInicio)
            {
                ModelState.AddModelError(
                    nameof(model.FechaFin),
                    "La fecha de finalización no puede ser anterior a la fecha de inicio.");
            }

            if (!ModelState.IsValid)
            {
                await CargarServicios(model);
                return View(model);
            }

            var paquete = await _contexto.Paquetes
                .FirstOrDefaultAsync(p => p.IdPaquete == model.IdPaquete);

            if (paquete == null)
            {
                return NotFound();
            }

            paquete.Nombre = model.Nombre.Trim();
            paquete.Descripcion = model.Descripcion?.Trim();
            paquete.Precio = model.Precio;
            paquete.FechaInicio = model.FechaInicio;
            paquete.FechaFin = model.FechaFin;
            paquete.Activo = model.Activo;

            await _contexto.SaveChangesAsync();

            await GuardarServicios(paquete.IdPaquete, model.ServiciosSeleccionados);

            TempData["Mensaje"] = "El paquete se actualizó correctamente.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Administrador)]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var paquete = await _contexto.Paquetes
                .FirstOrDefaultAsync(p => p.IdPaquete == id);

            if (paquete == null)
            {
                return NotFound();
            }

            paquete.Activo = !paquete.Activo;

            await _contexto.SaveChangesAsync();

            TempData["Mensaje"] = paquete.Activo
                ? "El paquete fue activado correctamente."
                : "El paquete fue desactivado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        private async Task CargarServicios(PaqueteViewModel model)
        {
            model.ServiciosDisponibles = await _contexto.Servicios
                .AsNoTracking()
                .OrderBy(s => s.Nombre)
                .ToListAsync();
        }

        private async Task GuardarServicios(int idPaquete, List<int> seleccionados)
        {
            var actuales = await _contexto.PaqueteServicios
                .Where(ps => ps.IdPaquete == idPaquete)
                .ToListAsync();

            var validos = await _contexto.Servicios
                .Where(s => seleccionados.Contains(s.IdServicio))
                .Select(s => s.IdServicio)
                .ToListAsync();

            foreach (var actual in actuales.Where(a => !validos.Contains(a.IdServicio)))
            {
                _contexto.PaqueteServicios.Remove(actual);
            }

            foreach (int idServicio in validos.Where(id => !actuales.Any(a => a.IdServicio == id)))
            {
                _contexto.PaqueteServicios.Add(new PaqueteServicioEntidad
                {
                    IdPaquete = idPaquete,
                    IdServicio = idServicio
                });
            }

            await _contexto.SaveChangesAsync();
        }
    }
}
