public static class EnumerableExtension
{
    public static IEnumerable<T> GetBatchByNumber<T>(
        this IEnumerable<T> source,
        int batchSize,
        int batchNumber)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (batchSize <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(batchSize),
                "Размер страницы должен быть больше нуля.");
        }

        if (batchNumber < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(batchNumber),
                "Номер страницы не может быть отрицательным.");
        }

        return source
            .Skip(batchSize * batchNumber)
            .Take(batchSize);
    }
}
