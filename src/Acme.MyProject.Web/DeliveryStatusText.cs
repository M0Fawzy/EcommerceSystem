using static Acme.MyProject.Entities.Enum;

namespace Acme.MyProject.Web
{
    public static class DeliveryStatusText
    {
        public static string ToText(this DeliveryStatus status) => status switch
        {
            DeliveryStatus.Assigned => "Assigned",
            DeliveryStatus.OutForDelivery => "Out for delivery",
            DeliveryStatus.Delivered => "Delivered",
            DeliveryStatus.Failed => "Failed",
            _ => ""
        };
    }
}