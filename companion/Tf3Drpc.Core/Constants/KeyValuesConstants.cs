namespace Tf3Drpc.Core.Constants;

/// <summary>
/// Characters of Valve's text format for key-value files, such as Steam's <c language="text">libraryfolders.vdf</c>.
/// </summary>
internal static class KeyValuesConstants
{
    public const char Quote = '"';

    public const char Escape = '\\';

    public const char BlockStart = '{';

    public const char BlockEnd = '}';

    public const string CommentStart = "//";
}
