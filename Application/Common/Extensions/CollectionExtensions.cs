namespace Application.Common.Extensions;

public static class CollectionExtensions
{
    public static (List<T> ToRemove, List<T> ToAdd, List<T> ToKeep) SplitChanges<T>(this IEnumerable<T> oldItems, IEnumerable<T> newItems)
    {
        var oldSet = oldItems.ToHashSet();
        var newSet = newItems.ToHashSet();

        var toAdd = newSet.Except(oldSet).ToList();
        var toRemove = oldSet.Except(newSet).ToList();
        var toKeep = oldSet.Intersect(newSet).ToList();

        return (toRemove, toAdd, toKeep);
    }
}