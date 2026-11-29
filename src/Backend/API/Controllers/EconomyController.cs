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
    public class EconomyController : ControllerBase
    {
        private readonly IEconomyService _economyService;
        private readonly Services.Interfaces.IOnlineGameService _game;

        /// <summary>Use the economy and game services for balances, shop purchases, and equipment.</summary>
        public EconomyController(IEconomyService economyService, Services.Interfaces.IOnlineGameService game)
        {
            _economyService = economyService;
            _game = game;
        }

        /// <summary>Read the player's balances by currency.</summary>
        [HttpGet("currencies")]
        public async Task<IActionResult> GetCurrencies()
        {
            var userId = User.GetPlayerIdOrEmpty();
            var balances = await _economyService.GetCurrenciesBalanceAsync(userId);
            return Ok(balances);
        }

        /// <summary>Return the signed-in player's shop listing filtered by the optional cosmetic type.</summary>
        [HttpGet("shop")]
        public async Task<IActionResult> GetShopItems([FromQuery] string? type)
        {
            var userId = User.GetPlayerIdOrEmpty();
            var items = await _economyService.GetShopItemsAsync(userId, type);
            return Ok(items);
        }

        /// <summary>Buy a cosmetic using the item and currency identifiers accepted by legacy clients.</summary>
        [HttpPost("buy")]
        public async Task<IActionResult> BuyCosmetic([FromBody] BuyCosmeticRequest request)
        {
            var userId = User.GetPlayerIdOrEmpty();
            return Ok(await _game.LegacyCosmetic(userId, request.CosmeticId, true, true, Request.Headers["Idempotency-Key"].FirstOrDefault() ?? Guid.NewGuid().ToString("N")));
        }

        /// <summary>Read the player's owned cosmetics and equipped item.</summary>
        [HttpGet("my-inventory")]
        public async Task<IActionResult> GetMyCosmetics()
        {
            var userId = User.GetPlayerIdOrEmpty();
            var list = await _economyService.GetMyCosmeticsAsync(userId);
            return Ok(list);
        }

        /// <summary>Equip an owned cosmetic through the item ID accepted by legacy clients.</summary>
        [HttpPost("equip")]
        public async Task<IActionResult> EquipCosmetic([FromBody] EquipCosmeticRequest request)
        {
            var userId = User.GetPlayerIdOrEmpty();
            return Ok(await _game.LegacyCosmetic(userId, request.CosmeticId, false, request.Equip, Request.Headers["Idempotency-Key"].FirstOrDefault() ?? Guid.NewGuid().ToString("N")));
        }
    }
}
