// lab:begin Step 9, from memory: a class Memory with a generic method Index(items, key). It returns a dictionary with a list of the items for each key.
public static class Memory
{
    public static Dictionary<TKey, List<T>> Index<T, TKey>(IEnumerable<T> items, Func<T, TKey> key) where TKey : notnull
    {
        var index = new Dictionary<TKey, List<T>>();
        foreach (var item in items)
        {
            if (!index.TryGetValue(key(item), out var list)) index[key(item)] = list = [];
            list.Add(item);
        }
        return index;
    }
}
// lab:end
