namespace LibrarySystem.Infrastructure.BookDocuments;

internal static class EmbeddingValidation
{
    public static void Validate(ReadOnlyMemory<float> embedding)
    {
        if (embedding.IsEmpty)
            throw new ArgumentException("An embedding cannot be empty.", nameof(embedding));

        bool hasNonZeroComponent = false;

        foreach (float component in embedding.Span)
        {
            if (!float.IsFinite(component))
                throw new ArgumentException("Embedding components must be finite.", nameof(embedding));

            if (component != 0)
                hasNonZeroComponent = true;
        }

        if (!hasNonZeroComponent)
            throw new ArgumentException("Cosine similarity requires a nonzero embedding.", nameof(embedding));
    }
}
