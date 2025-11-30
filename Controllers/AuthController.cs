using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using TaskFlow.Models;
using Microsoft.AspNetCore.Authorization;

namespace TaskFlow.Controllers
{
    public class AuthController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AuthController(ApplicationDbContext context)
        {
            _context = context;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login()
        {
            var email = Request.Form["Email"].ToString();
            var name = Request.Form["Name"].ToString();
            var returnUrl = Request.Form["ReturnUrl"].ToString();

            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError("Email", "L'email est requis.");
                return View();
            }

            var member = await _context.Members.FirstOrDefaultAsync(m => m.Email == email);
            if (member == null)
            {
                ModelState.AddModelError("Email", "Aucun membre avec cet email.");
                return View();
            }

            // Connexion
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, member.Name),
                new Claim(ClaimTypes.Email, member.Email),
                new Claim("MemberId", member.Id.ToString())
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Boards");
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register()
        {
            var name = Request.Form["Name"].ToString();
            var email = Request.Form["Email"].ToString();
            var avatarUrl = Request.Form["AvatarUrl"].ToString();
            var returnUrl = Request.Form["ReturnUrl"].ToString();

            if (string.IsNullOrWhiteSpace(name))
            {
                ModelState.AddModelError("Name", "Le nom est requis.");
            }
            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError("Email", "L'email est requis.");
            }

            if (!ModelState.IsValid)
            {
                return View();
            }

            var exists = await _context.Members.AnyAsync(m => m.Email == email);
            if (exists)
            {
                ModelState.AddModelError("Email", "Un compte existe déjà avec cet email.");
                return View();
            }

            var member = new Member
            {
                Name = name,
                Email = email,
                AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl,
                CreatedAt = DateTime.Now
            };
            _context.Members.Add(member);
            await _context.SaveChangesAsync();

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, member.Name),
                new Claim(ClaimTypes.Email, member.Email),
                new Claim("MemberId", member.Id.ToString())
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Boards");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Auth");
        }
    }
}
