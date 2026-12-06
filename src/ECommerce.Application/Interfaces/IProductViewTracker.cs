using System.Net;

namespace ECommerce.Application.Interfaces;

/// <summary>
/// Records that a visitor opened a product. Must be cheap: the call only queues the view;
/// it is de-duplicated per (product, visitor IP) and written to the database in batches.
/// </summary>
public interface IProductViewTracker
{
    void Track(Guid productId, IPAddress visitorIp);
}
