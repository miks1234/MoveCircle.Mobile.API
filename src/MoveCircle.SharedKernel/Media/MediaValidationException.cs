namespace MoveCircle.SharedKernel.Media;

public sealed class MediaValidationException : Exception
{
    public MediaValidationException(string key, IEnumerable<string> errors)
        : base("Media upload is invalid.")
    {
        Key = key;
        Errors = errors.ToArray();
    }

    public string Key { get; }

    public IReadOnlyCollection<string> Errors { get; }
}
