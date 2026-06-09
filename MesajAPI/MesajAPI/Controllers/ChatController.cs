using MesajAPI.Data;
using MesajAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MesajAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ChatController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("history/{target}")]
        public async Task<IActionResult> GetHistory(string target, [FromQuery] string user)
        {
            var groupRoom = await _context.ChatRooms
                .Include(c => c.Messages).ThenInclude(m => m.Sender)
                .Include(c => c.Messages).ThenInclude(m => m.Sender)
                .FirstOrDefaultAsync(r => r.Name == target && r.IsGroup);

            ChatRoom room = groupRoom;

            if (room == null)
            {
                string symmetricRoomName = string.Compare(user, target) < 0 ? $"{user}-{target}" : $"{target}-{user}";
                room = await _context.ChatRooms
                    .Include(c => c.Messages).ThenInclude(m => m.Sender)
                    .FirstOrDefaultAsync(r => r.Name == symmetricRoomName);
            }

            if (room == null) return Ok(new List<object>());
            var messages = room.Messages.OrderBy(m => m.SentAt).Select(m => new {
                senderUsername = m.Sender.UserName,
                displayName = string.IsNullOrWhiteSpace(m.Sender.FirstName)
                        ? m.Sender.UserName
                        : $"{m.Sender.FirstName} {m.Sender.LastName}",
                message = m.Content,
                time = m.SentAt.ToString("HH:mm")
            });

            return Ok(messages);
        }

        [HttpPost("add-user/{roomName}/{username}")]
        public async Task<IActionResult> AddUserToGroup(string roomName, string username)
        {
            var room = await _context.ChatRooms.Include(c => c.Members).FirstOrDefaultAsync(r => r.Name == roomName);
            var u = await _context.Users.FirstOrDefaultAsync(usr => usr.UserName == username);

            if (room == null || u == null) return BadRequest("Oda veya kullanıcı bulunamadı.");

            if (!room.Members.Any(m => m.UserId == u.Id))
            {
                room.Members.Add(new ChatRoomMember { ChatRoomId = room.Id, UserId = u.Id, Role = "Uye" });
                await _context.SaveChangesAsync();
            }
            return Ok(new { message = "Kullanıcı gruba eklendi!" });
        }

        [HttpPost("leave-group/{roomName}/{username}")]
        public async Task<IActionResult> LeaveGroup(string roomName, string username)
        {
            var room = await _context.ChatRooms.Include(c => c.Members).FirstOrDefaultAsync(r => r.Name == roomName);
            var u = await _context.Users.FirstOrDefaultAsync(usr => usr.UserName == username);

            if (room != null && u != null)
            {
                var member = room.Members.FirstOrDefault(m => m.UserId == u.Id);
                if (member != null)
                {
                    room.Members.Remove(member);
                    await _context.SaveChangesAsync();
                }
            }
            return Ok(new { message = "Gruptan başarıyla çıkıldı!" });
        }
        [HttpGet("my-chats/{username}")]
        public async Task<IActionResult> GetMyChats(string username)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserName == username);
            if (user == null) return NotFound("Kullanıcı bulunamadı.");

            var allRooms = await _context.ChatRooms
                .Include(c => c.Messages)
                .Include(c => c.Members)
                .ToListAsync();

            var myChats = new List<object>();

            foreach (var room in allRooms)
            {
                if (room.IsGroup && room.Members.Any(m => m.UserId == user.Id))
                {
                    myChats.Add(new
                    {
                        id = room.Id,
                        name = room.Name,
                        image = string.IsNullOrEmpty(room.ImageUrl) ? "noimage.jpg" : room.ImageUrl,
                        isGroup = true
                    });
                }
                else if (!room.IsGroup && room.Name.Contains(username) && room.Messages.Any())
                {
                    var users = room.Name.Split('-');
                    var otherUser = users.FirstOrDefault(u => u != username);

                    if (!string.IsNullOrEmpty(otherUser))
                    {
                        var targetUser = await _context.Users.FirstOrDefaultAsync(u => u.UserName == otherUser);
                        string img = string.IsNullOrEmpty(targetUser?.ProfileImageUrl) ? "noimage.jpg" : targetUser.ProfileImageUrl;

                        myChats.Add(new { id = room.Id, name = otherUser, image = img, isGroup = false });
                    }
                }
            }
            return Ok(myChats);
        }

        [HttpPost("create-advanced-group")]
        public async Task<IActionResult> CreateAdvancedGroup([FromForm] CreateAdvancedGroupDto request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.CreatorId))
                    return BadRequest("HATA: Kuran kişinin ID'si bulunamadı. (Oturumunuz düşmüş olabilir, sayfayı yenileyin)");

                if (string.IsNullOrEmpty(request.GroupName))
                    return BadRequest("HATA: Grup adı boş olamaz.");

                string imageUrl = "noimage.jpg";

                if (request.GroupImage != null && request.GroupImage.Length > 0)
                {
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(request.GroupImage.FileName);
                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "profiles");

                    if (!Directory.Exists(uploadsFolder))
                        Directory.CreateDirectory(uploadsFolder);

                    var filePath = Path.Combine(uploadsFolder, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await request.GroupImage.CopyToAsync(stream);
                    }
                    imageUrl = fileName;
                }

                var newRoom = new ChatRoom
                {
                    Name = request.GroupName,
                    ImageUrl = imageUrl,
                    IsGroup = true
                };

                _context.ChatRooms.Add(newRoom);
                await _context.SaveChangesAsync(); 

                _context.ChatRoomMembers.Add(new ChatRoomMember
                {
                    ChatRoomId = newRoom.Id,
                    UserId = request.CreatorId,
                    Role = "Kurucu"
                });

                if (request.MemberIds != null && request.MemberIds.Any())
                {
                    foreach (var userId in request.MemberIds)
                    {
                        _context.ChatRoomMembers.Add(new ChatRoomMember
                        {
                            ChatRoomId = newRoom.Id,
                            UserId = userId,
                            Role = "Uye"
                        });
                    }
                }

                await _context.SaveChangesAsync();
                return Ok(new { message = "Grup başarıyla kuruldu!", groupId = newRoom.Id });
            }
            catch (Exception ex)
            {
                var actualError = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return StatusCode(500, $"API İÇ HATASI: {actualError}");
            }
        }

        [HttpPost("kick-user")]
        public async Task<IActionResult> KickUser([FromBody] GroupActionDto request)
        {
            var actor = await _context.ChatRoomMembers
                .FirstOrDefaultAsync(m => m.ChatRoomId == request.GroupId && m.UserId == request.ActorId);

            if (actor == null || (actor.Role != "Kurucu" && actor.Role != "Admin"))
                return Unauthorized("Bu işlem için yetkiniz yok.");

            var targetMember = await _context.ChatRoomMembers
                .FirstOrDefaultAsync(m => m.ChatRoomId == request.GroupId && m.UserId == request.TargetUserId);

            if (targetMember != null)
            {
                _context.ChatRoomMembers.Remove(targetMember);
                await _context.SaveChangesAsync();
                return Ok("Kullanıcı gruptan atıldı.");
            }
            return BadRequest("Kullanıcı bulunamadı.");
        }

        [HttpPost("update-role")]
        public async Task<IActionResult> UpdateRole([FromBody] GroupRoleDto request)
        {
            var actor = await _context.ChatRoomMembers
                .FirstOrDefaultAsync(m => m.ChatRoomId == request.GroupId && m.UserId == request.ActorId);

            if (actor == null || actor.Role != "Kurucu")
                return Unauthorized("Sadece Kurucu rol ataması yapabilir.");

            var targetMember = await _context.ChatRoomMembers
                .FirstOrDefaultAsync(m => m.ChatRoomId == request.GroupId && m.UserId == request.TargetUserId);

            if (targetMember != null)
            {
                targetMember.Role = request.NewRole; 
                await _context.SaveChangesAsync();
                return Ok($"Kullanıcı rolü {request.NewRole} olarak güncellendi.");
            }
            return BadRequest("Kullanıcı bulunamadı.");
        }
        [HttpGet("group-details/{roomId}")]
        public async Task<IActionResult> GetGroupDetails(int roomId)
        {
            var room = await _context.ChatRooms
                .Include(c => c.Members).ThenInclude(m => m.User)
                .FirstOrDefaultAsync(r => r.Id == roomId);

            if (room == null) return NotFound("Grup bulunamadı.");

            return Ok(new
            {
                id = room.Id,
                name = room.Name,
                imageUrl = string.IsNullOrEmpty(room.ImageUrl) ? "noimage.jpg" : room.ImageUrl,
                members = room.Members.Select(m => new {
                    userId = m.UserId,
                    username = m.User?.UserName ?? "Bilinmiyor",
                    profileImage = string.IsNullOrEmpty(m.User?.ProfileImageUrl) ? "noimage.jpg" : m.User.ProfileImageUrl,
                    role = m.Role 
                }).ToList()
            });
        }

        public class CreateAdvancedGroupDto
        {
            public string GroupName { get; set; }
            public string CreatorId { get; set; }
            public List<string> MemberIds { get; set; } = new List<string>();

            public IFormFile? GroupImage { get; set; }
        }
        public class GroupActionDto { public int GroupId { get; set; } public string ActorId { get; set; } public string TargetUserId { get; set; } }
        public class GroupRoleDto : GroupActionDto { public string NewRole { get; set; } }
    }
}