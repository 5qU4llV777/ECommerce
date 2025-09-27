using System.Threading.Tasks;

namespace SalesService.Messaging
{
    public interface IEventPublisher
    {
        bool PublishOrderEvent(object orderEvent);
        Task<bool> PublishOrderEventAsync(object orderEvent);
    }
}