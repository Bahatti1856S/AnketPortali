using AspNetCoreHero.ToastNotification.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using AnketPortali.Models;
using AnketPortali.ViewModels;

namespace AnketPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class RoleController : Controller
    {
        private readonly RoleManager<AppRole> _roleManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly INotyfService _notify;

        public RoleController(RoleManager<AppRole> roleManager, UserManager<AppUser> userManager, INotyfService notify)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _notify = notify;
        }

        public async Task<IActionResult> Index()
        {
            var roles = _roleManager.Roles.ToList();
            var roleModels = new List<RoleModel>();
            foreach (var role in roles)
            {
                var users = await _userManager.GetUsersInRoleAsync(role.Name);
                roleModels.Add(new RoleModel { Id = role.Id, Name = role.Name, UserCount = users.Count });
            }
            return View(roleModels);
        }
        public IActionResult Add()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Add(RoleModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (await _roleManager.RoleExistsAsync(model.Name))
            {
                _notify.Error("Girilen Rol Adı Kayıtlıdır!");
                return View(model);
            }

            var role = new AppRole { Name = model.Name };
            await _roleManager.CreateAsync(role);
            _notify.Success("Rol Eklendi.");

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Update(string id)
        {
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
            {
                _notify.Error("Rol bulunamadı!");
                return RedirectToAction("Index");
            }
            var roleModel = new RoleModel { Id = role.Id, Name = role.Name };
            return View(roleModel);
        }

        [HttpPost]
        public async Task<IActionResult> Update(RoleModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var role = await _roleManager.FindByIdAsync(model.Id);
            if (role == null)
            {
                _notify.Error("Rol bulunamadı!");
                return RedirectToAction("Index");
            }
            if (role.Name == "Admin" || role.Name == "Uye")
            {
                _notify.Error("Admin ve Uye rollerinin adı değiştirilemez!");
                return View(model);
            }
            if (role.Name != model.Name && await _roleManager.RoleExistsAsync(model.Name))
            {
                _notify.Error("Girilen Rol Adı Kayıtlıdır!");
                return View(model);
            }

            role.Name = model.Name;
            await _roleManager.UpdateAsync(role);
            _notify.Success("Rol Güncellendi.");
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(string id)
        {
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
            {
                _notify.Error("Rol bulunamadı!");
                return RedirectToAction("Index");
            }
            var roleModel = new RoleModel { Id = role.Id, Name = role.Name };
            return View(roleModel);
        }

        [HttpPost]

        public async Task<IActionResult> Delete(RoleModel model)
        {
            var role = await _roleManager.FindByIdAsync(model.Id);
            if (role == null)
            {
                _notify.Error("Rol bulunamadı!");
                return RedirectToAction("Index");
            }
            var roleModel = new RoleModel { Id = role.Id, Name = role.Name };

            if (role.Name == "Admin" || role.Name == "Uye")
            {
                _notify.Error("Admin ve Uye rolleri silinemez!");
                return View(roleModel);
            }

            var users = await _userManager.GetUsersInRoleAsync(role.Name);
            if (users.Count > 0)
            {
                _notify.Error("Bu role ait kullanıcılar var, rol silinemez!");
                return View(roleModel);
            }

            await _roleManager.DeleteAsync(role);
            _notify.Success("Rol Silindi.");
            return RedirectToAction("Index");
        }
    }
}
