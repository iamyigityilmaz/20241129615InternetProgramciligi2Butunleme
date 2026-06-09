using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using MesajAPI.Data;
using MesajAPI.Models;
using MesajAPI.Hubs;
using Microsoft.AspNetCore.Identity;

namespace MesajAPI.Controllers
{
    [ApiController] // Hocanın yaptığı gibi genel Route'u buradan kaldırdık
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly IHubContext<MessageHub> _hubContext;

        public AdminController(AppDbContext context, UserManager<AppUser> userManager, IHubContext<MessageHub> hubContext)
        {
            _context = context;
            _userManager = userManager;
            _hubContext = hubContext;
        }

        [HttpGet]
        [Route("api/admin/users")] // Yollar tam hocanın yazdığı stilde
        public async Task<IActionResult> GetUsers()
        {
            var users = await _userManager.Users
                .Select(u => new { u.Id, u.UserName, u.FirstName, u.LastName })
                .ToListAsync();
            return Ok(users);
        }

        [HttpPost]
        [Route("api/admin/create-group")]
        public async Task<IActionResult> CreateGroup([FromBody] CreateGroupDto dto)
        {
            var group = new MessageGroup { GroupName = dto.GroupName };
            _context.MessageGroups.Add(group);
            await _context.SaveChangesAsync();
            return Ok(group);
        }

        [HttpPost]
        [Route("api/admin/send-direct")]
        public async Task<IActionResult> SendDirectMessage([FromBody] DirectMessageDto dto)
        {
            var message = new Message
            {
                SenderId = dto.SenderId,
                ReceiverId = dto.ReceiverId,
                Content = dto.Content
            };

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            await _hubContext.Clients.User(dto.ReceiverId).SendAsync("ReceiveDirectMessage", message);

            return Ok(message);
        }

        [HttpPost]
        [Route("api/admin/send-group")]
        public async Task<IActionResult> SendGroupMessage([FromBody] GroupMessageDto dto)
        {
            var group = await _context.MessageGroups.FindAsync(dto.GroupId);
            if (group == null) return NotFound("Grup bulunamadı.");

            var message = new Message
            {
                SenderId = dto.SenderId,
                GroupId = dto.GroupId,
                Content = dto.Content
            };

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            await _hubContext.Clients.Group(group.GroupName).SendAsync("ReceiveGroupMessage", message);

            return Ok(message);
        }

        [HttpPost]
        [Route("api/admin/create-user")]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserDto dto)
        {
            var user = new AppUser
            {
                UserName = dto.UserName,
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                Email = dto.UserName + "@test.com"
            };

            var result = await _userManager.CreateAsync(user, "Test1234!");

            if (result.Succeeded) return Ok(user);

            return BadRequest(result.Errors);
        }
    }

    public record CreateGroupDto(string GroupName);
    public record DirectMessageDto(string SenderId, string ReceiverId, string Content);
    public record GroupMessageDto(string SenderId, int GroupId, string Content);
    public record CreateUserDto(string UserName, string FirstName, string LastName);
}