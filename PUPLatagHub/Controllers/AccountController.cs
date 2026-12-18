using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PUPLatagHub.Data;
using PUPLatagHub.Models;
using PUPLatagHub.Services;

namespace PUPLatagHub.Controllers
{
    public class AccountController : Controller
    {
        private const int OtpExpiryMinutes = 3;
        private const int ResendCooldownSeconds = 60;

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly EmailService _emailService;
        private readonly ApplicationDbContext _context;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            EmailService emailService,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
            _context = context;
        }

        // 1. REGISTER
        [HttpGet]
        public IActionResult Register() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            bool studentExists = await _userManager.Users
                .AnyAsync(u => u.StudentNumber == model.StudentNumber);

            if (studentExists)
            {
                ModelState.AddModelError("StudentNumber", "This Student Number is already registered.");
                return View(model);
            }

            string otpCode = Random.Shared.Next(100000, 1000000).ToString();

            var user = new ApplicationUser
            {
                UserName = model.PupWebmail,
                Email = model.PupWebmail,
                FullName = model.FullName,
                CourseYearBlock = model.CourseYearBlock,
                StudentNumber = model.StudentNumber,
                EmailConfirmed = false,
                VerificationCode = otpCode,
                CodeExpiry = DateTime.Now.AddMinutes(OtpExpiryMinutes)
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                await _emailService.SendVerificationCodeAsync(user.Email, user.FullName, otpCode);
                return RedirectToAction(nameof(VerifyCode), new { email = user.Email });
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        // 2. 6-DIGIT VERIFICATION
        [HttpGet]
        public async Task<IActionResult> VerifyCode(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return RedirectToAction(nameof(Login));

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null || user.EmailConfirmed)
                return RedirectToAction(nameof(Login));

            return View(new VerifyCodeViewModel
            {
                Email = user.Email ?? email,
                RemainingSeconds = GetRemainingSeconds(user.CodeExpiry),
                ResendCooldownSeconds = GetResendCooldownSeconds(user.CodeExpiry)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VerifyCode(VerifyCodeViewModel model)
        {
            var user = !string.IsNullOrWhiteSpace(model.Email)
                ? await _userManager.FindByEmailAsync(model.Email)
                : null;

            model.RemainingSeconds = user != null ? GetRemainingSeconds(user.CodeExpiry) : 0;
            model.ResendCooldownSeconds = user != null ? GetResendCooldownSeconds(user.CodeExpiry) : 0;

            if (!ModelState.IsValid) return View(model);

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Account not found.");
                return View(model);
            }

            if (user.CodeExpiry == null || user.CodeExpiry < DateTime.Now)
            {
                model.RemainingSeconds = 0;
                model.ResendCooldownSeconds = 0;
                ModelState.AddModelError("Code", "Code expired. Click Resend code below to get a new one.");
                return View(model);
            }

            if (user.VerificationCode != model.Code)
            {
                ModelState.AddModelError("Code", "Invalid 6-digit verification code.");
                return View(model);
            }

            user.EmailConfirmed = true;
            user.VerificationCode = null;
            user.CodeExpiry = null;
            await _userManager.UpdateAsync(user);

            await _signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Home");
        }

        // 2b. RESEND 6-DIGIT VERIFICATION CODE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendCode(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return RedirectToAction(nameof(Login));

            var user = await _userManager.FindByEmailAsync(email);
            if (user == null || user.EmailConfirmed)
                return RedirectToAction(nameof(Login));

            int cooldownLeft = GetResendCooldownSeconds(user.CodeExpiry);
            if (cooldownLeft > 0)
            {
                TempData["Error"] = $"Please wait {cooldownLeft} second{(cooldownLeft == 1 ? "" : "s")} before requesting a new code.";
                return RedirectToAction(nameof(VerifyCode), new { email = user.Email });
            }

            string newCode = Random.Shared.Next(100000, 1000000).ToString();
            user.VerificationCode = newCode;
            user.CodeExpiry = DateTime.Now.AddMinutes(OtpExpiryMinutes);
            await _userManager.UpdateAsync(user);

            await _emailService.SendVerificationCodeAsync(user.Email!, user.FullName, newCode);

            TempData["Success"] = "A new 6-digit verification code has been sent to your PUP Webmail.";
            return RedirectToAction(nameof(VerifyCode), new { email = user.Email });
        }

        // 3. LOGIN
        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByEmailAsync(model.PupWebmail);
            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "Invalid PUP Webmail or password.");
                return View(model);
            }

            if (!user.EmailConfirmed)
            {
                string newCode = Random.Shared.Next(100000, 1000000).ToString();
                user.VerificationCode = newCode;
                user.CodeExpiry = DateTime.Now.AddMinutes(OtpExpiryMinutes);
                await _userManager.UpdateAsync(user);

                await _emailService.SendVerificationCodeAsync(user.Email!, user.FullName, newCode);
                return RedirectToAction(nameof(VerifyCode), new { email = user.Email });
            }

            var result = await _signInManager.PasswordSignInAsync(
                user, model.Password, model.RememberMe, lockoutOnFailure: false);

            if (result.Succeeded)
                return RedirectToAction("Index", "Home");

            ModelState.AddModelError(string.Empty, "Invalid PUP Webmail or password.");
            return View(model);
        }

        // 4. LOGOUT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // 5. SELLER PROFILE
        [HttpGet]
        public async Task<IActionResult> SellerProfile(string? sellerId)
        {
            var targetUserId = string.IsNullOrWhiteSpace(sellerId)
                ? User.FindFirstValue(ClaimTypes.NameIdentifier)
                : sellerId;

            if (string.IsNullOrWhiteSpace(targetUserId))
                return RedirectToAction(nameof(Login));

            var seller = await _userManager.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == targetUserId);

            if (seller == null)
                return NotFound();

            var products = await _context.Products
                .AsNoTracking()
                .Include(p => p.Reviews)
                .Include(p => p.CampusEvent)
                .Where(p => p.SellerId == seller.Id)
                .OrderByDescending(p => p.Id)
                .ToListAsync();

            var reviews = await _context.Reviews
                .AsNoTracking()
                .Include(r => r.Student)
                .Include(r => r.Product)
                .Where(r => r.Product!.SellerId == seller.Id)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            int completedOrders = await _context.PreOrders
                .AsNoTracking()
                .CountAsync(po => po.Product!.SellerId == seller.Id && po.Status == "Completed");

            var model = new SellerProfileViewModel
            {
                Seller = seller,
                Products = products,
                Reviews = reviews,
                CompletedOrdersCount = completedOrders,
                AverageRating = reviews.Any() ? reviews.Average(r => r.Rating) : 0
            };

            return View(model);
        }

        // 6. ACCESS DENIED
        [HttpGet]
        public IActionResult AccessDenied() => View();

        private static int GetRemainingSeconds(DateTime? codeExpiry)
        {
            if (codeExpiry == null) return 0;
            var remaining = (int)Math.Ceiling((codeExpiry.Value - DateTime.Now).TotalSeconds);
            return remaining > 0 ? remaining : 0;
        }

        private static int GetResendCooldownSeconds(DateTime? codeExpiry)
        {
            int remaining = GetRemainingSeconds(codeExpiry);
            int threshold = (OtpExpiryMinutes * 60) - ResendCooldownSeconds;
            int wait = remaining - threshold;
            return Math.Clamp(wait, 0, ResendCooldownSeconds);
        }
    }

    public class SellerProfileViewModel
    {
        public ApplicationUser Seller { get; set; } = new();
        public List<Product> Products { get; set; } = new();
        public List<Review> Reviews { get; set; } = new();
        public int CompletedOrdersCount { get; set; }
        public double AverageRating { get; set; }
    }

    public class RegisterViewModel
    {
        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, StringLength(30)]
        public string CourseYearBlock { get; set; } = string.Empty;

        [Required, StringLength(25)]
        public string StudentNumber { get; set; } = string.Empty;

        [Required, EmailAddress]
        [RegularExpression(@"^[a-zA-Z0-9._%+-]+@iskolarngbayan\.pup\.edu\.ph$",
            ErrorMessage = "Only official @iskolarngbayan.pup.edu.ph webmails are allowed.")]
        public string PupWebmail { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), MinLength(6)]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password), Compare("Password", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class VerifyCodeViewModel
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(6, MinimumLength = 6, ErrorMessage = "Enter the 6-digit code.")]
        public string Code { get; set; } = string.Empty;

        public int RemainingSeconds { get; set; }
        public int ResendCooldownSeconds { get; set; }
    }

    public class LoginViewModel
    {
        [Required, EmailAddress]
        [RegularExpression(@"^[a-zA-Z0-9._%+-]+@iskolarngbayan\.pup\.edu\.ph$",
            ErrorMessage = "Please enter your official PUP Webmail.")]
        public string PupWebmail { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }
}