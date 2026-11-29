using Entities.DTOs;

namespace Services.Interfaces;

/// <summary>Manages items offered in the in-game shop.</summary>
public interface IShopItemService
{
    /// <summary>Return the current listings and suggestions for supported paddle models that are still unlisted.</summary>
    Task<ShopItemsDto> List();
    /// <summary>Create a listing with its game configuration and prices in one transaction.</summary>
    Task<ShopItemDto> Create(SaveShopItemRequest request);
    /// <summary>Update a listing and its prices while retaining the item code used by clients.</summary>
    Task<ShopItemDto> Update(int cosmeticId, SaveShopItemRequest request);
    /// <summary>Delete a listing only when its game configuration and ownership allow removal.</summary>
    Task Delete(int cosmeticId);
}
