namespace AnimeShop.Models;

public sealed class OrderConflictException(string message) : InvalidOperationException(message);

public static class OrderOptions
{
    public const string Demo = "Demo";
    public const string Courier = "Courier";
    public const string Pickup = "Pickup";
    public const string Pending = "Pending";
    public const string DemoConfirmed = "DemoConfirmed";
    public const string InTransit = "InTransit";
    public const string Delivered = "Delivered";

    public static string PaymentLabel(string value) => value switch
    {
        Demo => "Демонстрационная оплата",
        Pending => "Ожидает подтверждения",
        DemoConfirmed => "Подтверждено в учебном режиме",
        _ => value
    };

    public static string DeliveryLabel(string value) => value switch
    {
        Courier => "Курьер",
        Pickup => "Самовывоз",
        Pending => "Готовится",
        InTransit => "Передан на доставку или готов к выдаче",
        Delivered => "Получен",
        _ => value
    };
}
