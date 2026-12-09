using Hotel.Data;
using Hotel.Data.Entidades;
using Hotel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Controllers
{
    [Authorize(Roles = Roles.Personal)]
    public class PaqueteController : Controller
    {
        private readonly HotelContext _contexto;

        public PaqueteController(HotelContext contexto)
        {
            _contexto = contexto;
        }

        // GET: Paquete
        public async Task<IActionResult> Index()
        {
            var paquetes = await _contexto.Paquetes
                .AsNoTracking()
                .OrderBy(p => p.Nombre)
                .ToListAsync();

            return View(paquetes);
        }

        // GET: Paquete/Crear
        public IActionResult Crear()
        {
            return View(new PaqueteViewModel());
        }

        // POST: Paquete/Crear
        [HttpPost]
        [ValidateAntiForgeryToken]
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

            TempData["Mensaje"] = "El paquete se registró correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Paquete/Editar/5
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
                Activo = paquete.Activo
            };

            return View(model);
        }

        // POST: Paquete/Editar
        [HttpPost]
        [ValidateAntiForgeryToken]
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

            TempData["Mensaje"] = "El paquete se actualizó correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // POST: Paquete/CambiarEstado/5
        [HttpPost]
        [ValidateAntiForgeryToken]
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
    }
}