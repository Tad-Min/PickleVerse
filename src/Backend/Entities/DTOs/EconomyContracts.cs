namespace Entities.DTOs;

public class CurrencyDto
{
    public int CurrencyId { get; set; }
    public string CurrencyName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Amount { get; set; }
}

public class CosmeticShopItemDto
{
    public int CosmeticId { get; set; }
    public string ItemCode { get; set; } = string.Empty;
    public string CosmeticName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Price { get; set; }
    public string Type { get; set; } = string.Empty; // PADDLE, OUTFIT, COURT, BALL, TITLE, EMOTE
    public int CurrencyId { get; set; }
    public string CurrencyName { get; set; } = string.Empty;
    public bool IsOwned { get; set; }
    public bool IsEquipped { get; set; }
}

public class PlayerCosmeticDto
{
    public int CosmeticId { get; set; }
    public string ItemCode { get; set; } = string.Empty;
    public string CosmeticName { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool Equipped { get; set; }
}

public class BuyCosmeticRequest
{
    public int CosmeticId { get; set; }
}

public class EquipCosmeticRequest
{
    public int CosmeticId { get; set; }
    public bool Equip { get; set; } = true;
}
