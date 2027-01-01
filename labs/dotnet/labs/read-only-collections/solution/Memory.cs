// lab:begin Step 9, from memory: a class Memory with a generic method Without(items, item). It returns a read-only copy without this item.
public static class Memory
{
    public static IReadOnlyList<T> Without<T>(IEnumerable<T> items, T item) =>
        items.Where(i => !EqualityComparer<T>.Default.Equals(i, item)).ToList().AsReadOnly();
}
// lab:end
