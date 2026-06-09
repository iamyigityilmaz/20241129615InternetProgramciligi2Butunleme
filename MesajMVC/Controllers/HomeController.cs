using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;
using System.Text;

namespace MesajMVC.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly HttpClient _httpClient;
        private readonly IWebHostEnvironment _env;

        public HomeController(IWebHostEnvironment env)
        {
            _env = env;
            _httpClient = new HttpClient();
            _httpClient.BaseAddress = new Uri("https://localhost:7197/");
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var response = await _httpClient.GetAsync($"api/user/{userId}");
            if (response.IsSuccessStatusCode)
            {
                var jsonString = await response.Content.ReadAsStringAsync();
                var user = JsonSerializer.Deserialize<JsonElement>(jsonString, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                ViewBag.ProfileImage = user.GetProperty("profileImageUrl").GetString() ?? "default-profile.png";
            }
            else
            {
                ViewBag.ProfileImage = "default-profile.png";
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfileImage(IFormFile newImage)
        {
            if (newImage == null || newImage.Length == 0)
                return RedirectToAction("Index");
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var uploadsFolder = Path.Combine(_env.WebRootPath, "images", "profiles");

            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }

            var imageName = Guid.NewGuid().ToString() + "_" + newImage.FileName;
            var filePath = Path.Combine(uploadsFolder, imageName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await newImage.CopyToAsync(stream);
            }
            var apiData = new { UserId = userId, ImageName = imageName };
            var content = new StringContent(JsonSerializer.Serialize(apiData), Encoding.UTF8, "application/json");
            await _httpClient.PostAsync("api/user/update-image", content);

            return RedirectToAction("Index");

        }

        [HttpPost]
        public async Task<IActionResult> RemoveProfileImage()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var apiData = new { UserId = userId, ImageName = "noimage.jpg" };
            var content = new StringContent(JsonSerializer.Serialize(apiData), Encoding.UTF8, "application/json");

            await _httpClient.PostAsync("api/user/update-image", content);

            return RedirectToAction("Index");
        }
    }
}