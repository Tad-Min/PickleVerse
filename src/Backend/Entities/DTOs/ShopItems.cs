using System.Text.Json.Serialization;

namespace Entities.DTOs;

[JsonConverter(typeof(JsonStringEnumConverter<ShopItemState>))]
public enum ShopItemState
{
    /// <summary>The default paddle owned by every player.</summary>
    Default,
    /// <summary>The item is visible and available for purchase in the game.</summary>
    OnSale,
    /// <summary>Existing owners can still use the item after it is withdrawn from sale.</summary>
    Stopped,
    /// <summary>Required catalog data is missing, which prevents display or purchase.</summary>
    Incomplete
}

public sealed class ShopItemDto
{
    public int CosmeticId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Collection { get; set; } = string.Empty;
    /// <summary>The checkout price. Zero disables purchases in this currency.</summary>
    public int TokenpadPrice { get; set; }
    public int ElitePrice { get; set; }
    public int ReleaseOrder { get; set; }
    public bool Premium { get; set; }
    public int Owners { get; set; }
    public ShopItemState State { get; set; }
    /// <summary>The reason an item has Incomplete status.</summary>
    public string? Issue { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
}

/// <summary>An in-game paddle model with suggested shop listing content.</summary>
public sealed class ShopSkinDto
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Collection { get; set; } = string.Empty;
    public bool Premium { get; set; }
}

public sealed class ShopItemsDto
{
    public List<ShopItemDto> Items { get; set; } = [];
    /// <summary>Paddle models awaiting a shop listing.</summary>
    public List<ShopSkinDto> AvailableSkins { get; set; } = [];
}

public sealed class SaveShopItemRequest
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Collection { get; set; } = string.Empty;
    public int TokenpadPrice { get; set; }
    public int ElitePrice { get; set; }
    public bool Premium { get; set; }
}
