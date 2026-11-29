using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Entities.DTOs;
using Services.Interfaces;

namespace API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class FriendsController : ControllerBase
    {
        private readonly IFriendService _friendService;

        /// <summary>Use the friend service for relationship requests and blocks.</summary>
        public FriendsController(IFriendService friendService)
        {
            _friendService = friendService;
        }

        /// <summary>Create a friend request from the sender to an eligible recipient.</summary>
        [HttpPost("request")]
        public async Task<IActionResult> SendFriendRequest([FromBody] SendFriendRequestDto request)
        {
            var senderId = User.GetPlayerIdOrEmpty();
            var success = await _friendService.SendFriendRequestAsync(senderId, request.ReceiverId);
            if (!success)
                return BadRequest(new { message = "Gửi lời mời kết bạn thất bại (đã kết bạn hoặc người này bị chặn)." });
            return Ok(new { message = "Đã gửi lời mời kết bạn!" });
        }

        /// <summary>Accept or decline a pending friend request and establish the friendship when accepted.</summary>
        [HttpPost("respond")]
        public async Task<IActionResult> RespondFriendRequest([FromBody] RespondFriendRequestDto request)
        {
            var userId = User.GetPlayerIdOrEmpty();
            var success = await _friendService.RespondFriendRequestAsync(userId, request);
            if (!success)
                return BadRequest(new { message = "Xử lý yêu cầu kết bạn thất bại." });
            return Ok(new { message = request.Accept ? "Đã chấp nhận lời mời kết bạn!" : "Đã từ chối lời mời kết bạn." });
        }

        /// <summary>Read the current player's friends and their profile details.</summary>
        [HttpGet]
        public async Task<IActionResult> GetFriends()
        {
            var userId = User.GetPlayerIdOrEmpty();
            var list = await _friendService.GetFriendsListAsync(userId);
            return Ok(list);
        }

        /// <summary>Remove the friendship between the current player and the specified account.</summary>
        [HttpDelete("{friendId}")]
        public async Task<IActionResult> RemoveFriend(Guid friendId)
        {
            var userId = User.GetPlayerIdOrEmpty();
            var success = await _friendService.UnfriendAsync(userId, friendId);
            if (!success)
                return BadRequest(new { message = "Hủy kết bạn thất bại." });
            return Ok(new { message = "Đã hủy kết bạn thành công." });
        }

        /// <summary>Block interactions with the selected account and update related friend state.</summary>
        [HttpPost("block/{targetUserId}")]
        public async Task<IActionResult> BlockUser(Guid targetUserId)
        {
            var userId = User.GetPlayerIdOrEmpty();
            var success = await _friendService.BlockUserAsync(userId, targetUserId);
            if (!success)
                return BadRequest(new { message = "Chặn người dùng thất bại." });
            return Ok(new { message = "Đã chặn người dùng này thành công." });
        }
    }
}
