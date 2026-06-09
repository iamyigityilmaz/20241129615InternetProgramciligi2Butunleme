using MesajAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MesajAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly UserManager<AppUser> _userManager;

        public UserController(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            return Ok(new { user.Id, user.UserName, profileImageUrl = user.ProfileImageUrl });
        }

        [HttpPost("update-image")]
        public async Task<IActionResult> UpdateImage([FromBody] UpdateImageDto dto)
        {
            var user = await _userManager.FindByIdAsync(dto.UserId);
            if (user == null) return NotFound();

            user.ProfileImageUrl = dto.ImageName;
            await _userManager.UpdateAsync(user);

            return Ok();
        }
        [HttpGet("search/{username}")]
        public IActionResult SearchUser(string username)
        {
            var users = _userManager.Users
                .Where(u => u.UserName.Contains(username))
                .Select(u => new {
                    id = u.Id, 
                    username = u.UserName,
                    profileImage = string.IsNullOrEmpty(u.ProfileImageUrl) ? "noimage.jpg" : u.ProfileImageUrl
                })
                .Take(10)
                .ToList();

            if (!users.Any()) return NotFound(new { message = "Kullanıcı bulunamadı." });

            return Ok(users);
        }
        [HttpPost("update-profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto model)
        {
            var user = await _userManager.FindByIdAsync(model.UserId);
            if (user == null) return NotFound(new { message = "Kullanıcı bulunamadı." });

            user.FirstName = model.FirstName;
            user.LastName = model.LastName;

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                return Ok(new { message = "Profil başarıyla güncellendi!" });
            }
            return BadRequest("Güncelleme başarısız oldu.");
        }

    public class UpdateProfileDto
    {
        public string UserId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
    }
    }

    public record UpdateImageDto(string UserId, string ImageName);
}