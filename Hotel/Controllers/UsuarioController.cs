using Hotel.Data;
using Hotel.Data.Entidades;
using Hotel.Models;
using Hotel.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Hotel.Controllers
{
    [Authorize(Roles = Roles.Personal)]
    public class UsuarioController : Controller
    {
        private readonly HotelContext _contexto;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly UsuarioHotelService _usuarioHotelService;

        public UsuarioController(
            HotelContext contexto,
            UserManager<IdentityUser> userManager,
            UsuarioHotelService usuarioHotelService)
        {
            _contexto = contexto;
            _userManager = userManager;
            _usuarioHotelService = usuarioHotelService;
        }

        // GET: Usuario
        public async Task<IActionResult> Index(
            string? buscar,
            string? rol)
        {
            var consulta = _contexto.Usuarios
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(buscar))
            {
                buscar = buscar.Trim();

                consulta = consulta.Where(u =>
                    u.Nombre.Contains(buscar) ||
                    u.Cedula.Contains(buscar) ||
                    u.Correo.Contains(buscar));
            }

            if (!string.IsNullOrWhiteSpace(rol))
            {
                consulta = consulta.Where(u => u.Rol == rol);
            }

            var usuarios = await consulta
                .OrderBy(u => u.Nombre)
                .ToListAsync();

            ViewBag.Buscar = buscar;
            ViewBag.Rol = rol;

            return View(usuarios);
        }

        // GET: Usuario/Crear
        [Authorize(Roles = Roles.Administrador + "," + Roles.Recepcionista)]
        public IActionResult Crear()
        {
            var modelo = new UsuarioViewModel();

            // El recepcionista solamente puede registrar clientes.
            if (User.IsInRole(Roles.Recepcionista))
            {
                modelo.Rol = Roles.Cliente;
            }

            return View(modelo);
        }

        // POST: Usuario/Crear
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Administrador + "," + Roles.Recepcionista)]
        public async Task<IActionResult> Crear(
            UsuarioViewModel model)
        {
            // Valida los roles permitidos según el usuario que registra.
            if (User.IsInRole(Roles.Recepcionista))
            {
                model.Rol = Roles.Cliente;
            }
            else if (!Roles.Todos.Contains(model.Rol))
            {
                ModelState.AddModelError(
                    nameof(model.Rol),
                    "El rol seleccionado no es válido.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.Cedula = model.Cedula.Trim();

            bool cedulaExiste = await _contexto.Usuarios
                .AnyAsync(u => u.Cedula == model.Cedula);

            if (cedulaExiste)
            {
                ModelState.AddModelError(
                    nameof(model.Cedula),
                    "Esta cédula ya se encuentra registrada.");

                return View(model);
            }
            var usuarioIdentity = new IdentityUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim()
            };

            var resultado = await _userManager.CreateAsync(
                usuarioIdentity,
                model.Password);

            if (!resultado.Succeeded)
            {
                foreach (var error in resultado.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                return View(model);
            }

            var resultadoRol = await _userManager.AddToRoleAsync(
                usuarioIdentity,
                model.Rol);

            if (!resultadoRol.Succeeded)
            {
                await _userManager.DeleteAsync(usuarioIdentity);

                foreach (var error in resultadoRol.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                return View(model);
            }

            try
            {
                _usuarioHotelService.AsegurarRegistroAdministrativo(
                    usuarioIdentity.Id,
                    model.Nombre,
                    model.Cedula,
                    model.Telefono,
                    model.Direccion,
                    model.Rol);
            }
            catch
            {
                ModelState.AddModelError(
                    string.Empty,
                    "No fue posible guardar los datos del usuario.");

                return View(model);
            }

            TempData["Mensaje"] = "El usuario se registró correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Usuario/Editar/5
        [Authorize(Roles = Roles.Administrador)]
        public async Task<IActionResult> Editar(int id)
        {
            var usuario = await _contexto.Usuarios
                .FirstOrDefaultAsync(u => u.IdUsuario == id);

            if (usuario == null)
            {
                return NotFound();
            }

            var modelo = new EditarUsuarioViewModel
            {
                IdUsuario = usuario.IdUsuario,
                Nombre = usuario.Nombre,
                Cedula = usuario.Cedula,
                Email = usuario.Correo,
                Telefono = usuario.Telefono ?? "",
                Direccion = usuario.Direccion,
                Rol = usuario.Rol
            };

            return View(modelo);
        }

        // POST: Usuario/Editar
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Administrador)]
        public async Task<IActionResult> Editar(
            EditarUsuarioViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var usuario = await _contexto.Usuarios
                .FirstOrDefaultAsync(u => u.IdUsuario == model.IdUsuario);

            if (usuario == null)
            {
                return NotFound();
            }

            // Evita cédulas duplicadas.
            bool cedulaExiste = await _contexto.Usuarios
                .AnyAsync(u =>
                    u.Cedula == model.Cedula.Trim() &&
                    u.IdUsuario != model.IdUsuario);

            if (cedulaExiste)
            {
                ModelState.AddModelError(
                    nameof(model.Cedula),
                    "Esta cédula ya se encuentra registrada.");

                return View(model);
            }

            // Valida correo duplicado en la tabla Usuario.
            string correo = model.Email.Trim();

            bool correoExiste = await _contexto.Usuarios
                .AnyAsync(u =>
                    u.Correo.ToLower() == correo.ToLower() &&
                    u.IdUsuario != model.IdUsuario);

            if (correoExiste)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "Este correo ya se encuentra registrado.");

                return View(model);
            }

            if (!Roles.Todos.Contains(model.Rol))
            {
                ModelState.AddModelError(
                    nameof(model.Rol),
                    "El rol seleccionado no es válido.");

                return View(model);
            }

            // Actualiza también ASP.NET Identity.
            if (!string.IsNullOrEmpty(usuario.IdentityId))
            {
                var usuarioIdentity = await _userManager
                    .FindByIdAsync(usuario.IdentityId);

                if (usuarioIdentity == null)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "No se encontró la cuenta de acceso del usuario.");

                    return View(model);
                }

                var correoIdentity = await _userManager
                    .FindByEmailAsync(correo);

                if (correoIdentity != null &&
                    correoIdentity.Id != usuarioIdentity.Id)
                {
                    ModelState.AddModelError(
                        nameof(model.Email),
                        "Este correo ya pertenece a otra cuenta.");

                    return View(model);
                }

                usuarioIdentity.Email = correo;
                usuarioIdentity.UserName = correo;
                usuarioIdentity.NormalizedEmail =
                    _userManager.NormalizeEmail(correo);
                usuarioIdentity.NormalizedUserName =
                    _userManager.NormalizeName(correo);

                var resultadoIdentity = await _userManager
                    .UpdateAsync(usuarioIdentity);

                if (!resultadoIdentity.Succeeded)
                {
                    foreach (var error in resultadoIdentity.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    return View(model);
                }

                // Actualiza el rol.
                var rolesActuales = await _userManager
                    .GetRolesAsync(usuarioIdentity);

                var quitarRoles = await _userManager
                    .RemoveFromRolesAsync(usuarioIdentity, rolesActuales);

                if (!quitarRoles.Succeeded)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "No fue posible actualizar el rol.");

                    return View(model);
                }

                var agregarRol = await _userManager
                    .AddToRoleAsync(usuarioIdentity, model.Rol);

                if (!agregarRol.Succeeded)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "No fue posible asignar el nuevo rol.");

                    return View(model);
                }
            }

            // Actualiza la tabla Usuario.
            usuario.Nombre = model.Nombre.Trim();
            usuario.Cedula = model.Cedula.Trim();
            usuario.Correo = correo;
            usuario.Telefono = model.Telefono.Trim();
            usuario.Direccion = string.IsNullOrWhiteSpace(model.Direccion)
                ? null
                : model.Direccion.Trim();
            usuario.Rol = model.Rol;

            await _contexto.SaveChangesAsync();

            TempData["Mensaje"] = "El usuario se actualizó correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // POST: Usuario/CambiarEstado/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Administrador)]
        public async Task<IActionResult> CambiarEstado(int id)
        {
            var usuario = await _contexto.Usuarios
                .FirstOrDefaultAsync(u => u.IdUsuario == id);

            if (usuario == null)
            {
                return NotFound();
            }

            // Evita que el administrador desactive su propia cuenta.
            var usuarioActual = await _userManager.GetUserAsync(User);

            if (usuario.Activo &&
                usuario.IdentityId == usuarioActual?.Id)
            {
                TempData["Mensaje"] = "No puede desactivar su propia cuenta.";
                return RedirectToAction(nameof(Index));
            }

            usuario.Activo = !usuario.Activo;

            await _contexto.SaveChangesAsync();

            TempData["Mensaje"] = usuario.Activo
                ? "El usuario fue activado correctamente."
                : "El usuario fue desactivado correctamente.";

            return RedirectToAction(nameof(Index));
        }
    }
}