using Domain.Entities.Business;

namespace Infrastructure.EntityFrameworkCore;

internal static class SaasSubscriptionQueries
{
    public static IQueryable<SaasSubscription> WithAssignedPackage(this IQueryable<SaasSubscription> subscriptions) =>
        subscriptions.Where(s => s.DeletedAt == null
                                 && s.Partner != null && s.Partner.DeletedAt == null && s.Partner.IsCustomer
                                 && s.Product != null && s.Product.DeletedAt == null
                                 && s.SaasCategory != null && s.SaasCategory.DeletedAt == null
                                 && s.SaasCategory.ProductId == s.ProductId);
}
