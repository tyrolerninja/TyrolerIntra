using System.Linq;
using TirolerbandAalburg.Data.Enums;

namespace TirolerbandAalburg.Web.Helpers;

public static class EnumExtensions
{
    public static readonly HashSet<EventType> DisabledEventTypes = new()
    {
        // Add event types here to disable them (no longer selectable, but still shown for existing gigs)
    };

    public static IEnumerable<EventType> GetActiveEventTypes() =>
        Enum.GetValues<EventType>().Where(et => !DisabledEventTypes.Contains(et));

    public static string ToDisplayString(this EventType eventType) => eventType switch
    {
        EventType.Festivaloptræden => "Festivaloptræden",
        EventType.PrivatFest       => "Privat fest",
        EventType.Firmafest        => "Firmafest",
        EventType.Byfest           => "Byfest",
        EventType.Markedsoptræden  => "Markedsoptræden",
        EventType.Anden            => "Anden",
        _                          => eventType.ToString()
    };

    public static string ToDisplayString(this GigStatus status) => status switch
    {
        GigStatus.Request      => "Anmodning",
        GigStatus.ContractSent => "Kontrakt sendt",
        GigStatus.Confirmed    => "Bekræftet",
        GigStatus.Cancelled    => "Aflyst",
        _                      => status.ToString()
    };

    public static string ToDisplayString(this RsvpStatus status) => status switch
    {
        RsvpStatus.NoResponse => "Mangler svar",
        RsvpStatus.Accepted   => "Accepteret",
        RsvpStatus.Declined   => "Afvist",
        _                     => status.ToString()
    };

    public static string ToBadgeClass(this GigStatus status) => status switch
    {
        GigStatus.Request      => "badge-request",
        GigStatus.ContractSent => "badge-contract-sent",
        GigStatus.Confirmed    => "badge-confirmed",
        GigStatus.Cancelled    => "badge-cancelled",
        _                      => "bg-secondary"
    };

    public static string ToRsvpIcon(this RsvpStatus status) => status switch
    {
        RsvpStatus.Accepted   => "bi-check-circle-fill text-success",
        RsvpStatus.Declined   => "bi-x-circle-fill text-danger",
        RsvpStatus.NoResponse => "bi-circle text-muted",
        _                     => "bi-circle text-muted"
    };
}
