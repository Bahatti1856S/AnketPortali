using AspNetCoreHero.ToastNotification.Abstractions;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using AnketPortali.Hubs;
using AnketPortali.Models;
using AnketPortali.Repositories;
using AnketPortali.ViewModels;

namespace AnketPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {

        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<AppRole> _roleManager;
        private readonly SurveyRepository _surveyRepository;
        private readonly IMapper _mapper;
        private readonly INotyfService _notyf;
        private readonly IHubContext<GeneralHub> _generalHub;
        public UserController(UserManager<AppUser> userManager, RoleManager<AppRole> roleManager, IMapper mapper, INotyfService notyf, SurveyRepository surveyRepository, IHubContext<GeneralHub> generalHub)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _mapper = mapper;
            _notyf = notyf;
            _surveyRepository = surveyRepository;
            _generalHub = generalHub;
        }


        public async Task<IActionResult> Index()
        {
            var users = _userManager.Users.ToList();
            var userModels = _mapper.Map<List<UserModel>>(users);

            foreach (var item in userModels)
            {
                var user = await _userManager.FindByIdAsync(item.Id);
                var roles = await _userManager.GetRolesAsync(user);
                item.Roles = string.Join(", ", roles);
            }

            return View(userModels);
        }


        public IActionResult Add()
        {
            ViewBag.Roles = RoleList();
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Add(RegisterModel model)
        {
            ViewBag.Roles = RoleList();

            if (!ModelState.IsValid)
            {
                return View(model);
            }
            if (model.Password != model.PasswordConfirm)
            {
                _notyf.Error("Parolalar Uyuşmuyor!");
                return View(model);
            }

            var identityResult = await _userManager.CreateAsync(new() { UserName = model.UserName, Email = model.Email, FullName = model.FullName }, model.Password);

            if (!identityResult.Succeeded)
            {
                foreach (var item in identityResult.Errors)
                {
                    ModelState.AddModelError("", item.Description);
                    _notyf.Error(item.Description);
                }

                return View(model);
            }

            // seçilen rol eklenir, seçilmezse Uye rolü eklenir
            var user = await _userManager.FindByNameAsync(model.UserName);
            if (string.IsNullOrEmpty(model.Role))
            {
                model.Role = "Uye";
            }
            await _userManager.AddToRoleAsync(user, model.Role);

            int userCount = (await _userManager.GetUsersInRoleAsync("Uye")).Count;
            await _generalHub.Clients.All.SendAsync("onUserAdd", userCount);
            _notyf.Success("Üye Kaydı Yapılmıştır.");

            return RedirectToAction("Index");
        }
        public async Task<IActionResult> Update(string id)
        {

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                _notyf.Error("Kullanıcı bulunamadı!");
                return RedirectToAction("Index");
            }
            var userModel = _mapper.Map<UserModel>(user);
            var roles = await _userManager.GetRolesAsync(user);
            userModel.Role = roles.FirstOrDefault();
            ViewBag.Roles = RoleList();
            return View(userModel);
        }

        [HttpPost]
        public async Task<IActionResult> Update(UserModel model)
        {
            ViewBag.Roles = RoleList();

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null)
            {
                _notyf.Error("Kullanıcı bulunamadı!");
                return RedirectToAction("Index");
            }
            if (!string.IsNullOrEmpty(model.Role) && !await _roleManager.RoleExistsAsync(model.Role))
            {
                _notyf.Error("Seçilen rol bulunamadı!");
                return View(model);
            }
            var roles = await _userManager.GetRolesAsync(user);

            if (roles.Contains("Admin") && model.Role != "Admin")
            {
                var admins = await _userManager.GetUsersInRoleAsync("Admin");
                if (admins.Count < 2)
                {
                    _notyf.Error("Sistemde En Az Bir Adet Yönetici Üye Olması Gerekir!");
                    return View(model);
                }

            }
            user.FullName = model.FullName;
            user.Email = model.Email;
            user.UserName = model.UserName;
            var identityResult = await _userManager.UpdateAsync(user);

            if (!identityResult.Succeeded)
            {
                foreach (var item in identityResult.Errors)
                {
                    ModelState.AddModelError("", item.Description);
                    _notyf.Error(item.Description);
                }

                return View(model);
            }

            // eski rollerden çıkarılır, seçilen rol eklenir
            if (!string.IsNullOrEmpty(model.Role))
            {
                await _userManager.RemoveFromRolesAsync(user, roles);
                await _userManager.AddToRoleAsync(user, model.Role);
            }

            _notyf.Success("Kullanıcı Güncellendi");
            return RedirectToAction("Index");
        }
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                _notyf.Error("Kullanıcı bulunamadı!");
                return RedirectToAction("Index");
            }
            var userModel = _mapper.Map<UserModel>(user);
            return View(userModel);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(UserModel model)
        {
            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null)
            {
                _notyf.Error("Kullanıcı bulunamadı!");
                return RedirectToAction("Index");
            }
            var userModel = _mapper.Map<UserModel>(user);

            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                var admins = await _userManager.GetUsersInRoleAsync("Admin");
                if (admins.Count < 2)
                {
                    _notyf.Error("Sistemde En Az Bir Adet Yönetici Üye Olması Gerekir!");
                    return View(userModel);
                }

            }

            if (_surveyRepository.Where(s => s.UserId == model.Id).Count() > 0)
            {
                _notyf.Error("Bu kullanıcıya ait anketler var, önce anketleri silin!");
                return View(userModel);
            }

            await _userManager.DeleteAsync(user);
            int userCount = (await _userManager.GetUsersInRoleAsync("Uye")).Count;
            await _generalHub.Clients.All.SendAsync("onUserDelete", userCount);

            _notyf.Success("Kullanıcı Silindi");
            return RedirectToAction("Index");
        }

        private List<SelectListItem> RoleList()
        {
            var roles = _roleManager.Roles.ToList();
            var roleList = roles.Select(x => new SelectListItem
            {
                Text = x.Name,
                Value = x.Name
            }).ToList();
            return roleList;
        }

    }
}
