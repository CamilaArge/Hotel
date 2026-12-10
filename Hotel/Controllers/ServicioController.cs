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
    public class ServicioController : Controller
    {
        private readonly HotelContext _contexto;
        private readonly FechaService _fechaService;

        public ServicioController(HotelContext contexto, FechaService fechaService)
        {
            _contexto = contexto;
            _fechaService = fechaService;
        }

        public async Task<IActionResult> Index()
        {
            var servicios = await _contexto.Servicios
                .AsNoTracking()
                .OrderBy(s => s.Nombre)
                .ToListAsync();

            return View(servicios);
        }

        public IActionResult Crear()
        {
            return View(new ServicioViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(ServicioViewModel model)
        {
            string nombre = model.Nombre?.Trim() ?? string.Empty;

            if (await _contexto.Servicios.AnyAsync(s => s.Nombre == nombre))
            {
                ModelState.AddModelError(nameof(model.Nombre), "Ya existe un servicio con ese nombre.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            _contexto.Servicios.Add(new ServicioEntidad
            {
                Nombre = nombre,
                Descripcion = model.Descripcion?.Trim(),
                FechaRegistro = _fechaService.ObtenerFechaActual()
            });

            await _contexto.SaveChangesAsync();

            TempData["Mensaje"] = "El servicio se registró correctamente.";

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Editar(int id)
        {
            var servicio = await _contexto.Servicios
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.IdServicio == id);

            if (servicio == null)
            {
                return NotFound();
            }

            return View(new ServicioViewModel
            {
                IdServicio = servicio.IdServicio,
                Nombre = servicio.Nombre,
                Descripcion = servicio.Descripcion
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(ServicioViewModel model)
        {
            string nombre = model.Nombre?.Trim() ?? string.Empty;

            if (await _contexto.Servicios.AnyAsync(s => s.Nombre == nombre && s.IdServicio != model.IdServicio))
            {
                ModelState.AddModelError(nameof(model.Nombre), "Ya existe un servicio con ese nombre.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var servicio = await _contexto.Servicios
                .FirstOrDefaultAsync(s => s.IdServicio == model.IdServicio);

            if (servicio == null)
            {
                return NotFound();
            }

            servicio.Nombre = nombre;
            servicio.Descripcion = model.Descripcion?.Trim();

            await _contexto.SaveChangesAsync();

            TempData["Mensaje"] = "El servicio se actualizó correctamente.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int id)
        {
            var servicio = await _contexto.Servicios
                .FirstOrDefaultAsync(s => s.IdServicio == id);

            if (servicio == null)
            {
                return NotFound();
            }

            if (await _contexto.PaqueteServicios.AnyAsync(ps => ps.IdServicio == id))
            {
                TempData["Mensaje"] = "No se puede eliminar un servicio incluido en un paquete.";
                return RedirectToAction(nameof(Index));
            }

            _contexto.Servicios.Remove(servicio);

            await _contexto.SaveChangesAsync();

            TempData["Mensaje"] = "El servicio se eliminó correctamente.";

            return RedirectToAction(nameof(Index));
        }
    }
}
