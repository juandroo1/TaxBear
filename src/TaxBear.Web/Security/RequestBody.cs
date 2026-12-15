namespace TaxBear.Web.Security;

/// <summary>Liest den Body einer Anfrage an die APIs nur bis zu einer Grenze (Tasks 5.2 und 5.3).</summary>
internal static class RequestBody
{
    /// <summary>
    /// Liest den Body bis <paramref name="maxBytes"/>; ist er grösser, <c>null</c>. Auch ohne angekündigte Länge liest es
    /// nie mehr als die Grenze und ein Stück.
    /// </summary>
    public static async Task<byte[]?> ReadAsync(HttpRequest request, int maxBytes, CancellationToken cancellationToken)
    {
        if (request.ContentLength > maxBytes)
        {
            return null;
        }

        using var buffer = new MemoryStream();
        var chunk = new byte[4096];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > maxBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}
