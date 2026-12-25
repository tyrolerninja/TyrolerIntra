using TirolerbandAalburg.Data.Enums;
using TirolerbandAalburg.Data.Models;

namespace TirolerbandAalburg.Web.Services;

public record GigRsvpSummary(int Accepted, int Declined, int Pending)
{
    public static GigRsvpSummary For(Gig gig, IEnumerable<User> activeMembers)
    {
        var statuses = gig.GigMembers.ToDictionary(gm => gm.UserId, gm => gm.RsvpStatus);
        var accepted = 0;
        var declined = 0;
        var pending = 0;

        foreach (var member in activeMembers)
        {
            statuses.TryGetValue(member.Id, out var status);
            switch (status)
            {
                case RsvpStatus.Accepted:
                    accepted++;
                    break;
                case RsvpStatus.Declined:
                    declined++;
                    break;
                default:
                    pending++;
                    break;
            }
        }

        return new GigRsvpSummary(accepted, declined, pending);
    }
}
