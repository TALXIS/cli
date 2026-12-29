namespace TALXIS.CLI.Platform.Dataverse.Application.Sdk;

/// <summary>
/// Maps an image file extension to the Dataverse <c>webresource.webresourcetype</c> value.
/// </summary>
internal static class WebResourceImageType
{
    public const int Xml = 4;

    public static int FromPath(string path)
    {
        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".png" => 5,
            ".jpg" or ".jpeg" => 6,
            ".gif" => 7,
            ".ico" => 10,
            ".svg" => 11,
            var ext => throw new ArgumentException(
                $"Logo '{path}' has an unsupported extension '{ext}'. Use .svg, .png, .jpg, .gif or .ico."),
        };
    }
}
