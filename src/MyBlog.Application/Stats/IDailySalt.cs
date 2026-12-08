namespace MyBlog.Application.Stats;

/// <summary>A random value that changes every UTC day and is never stored, so visitor hashes can't be linked across days.</summary>
public interface IDailySalt
{
    string Current { get; }
}
