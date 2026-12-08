using System.Security.Cryptography;
using MyBlog.Application.Stats;

namespace MyBlog.Infrastructure.Stats;

// shortcut: the salt lives in memory, so a restart starts a new one and that day's unique count can double-count; persist it if that matters.
public class DailySalt : IDailySalt
{
    private readonly Lock _lock = new();
    private DateOnly _day;
    private string _salt = "";

    public string Current
    {
        get
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            lock (_lock)
            {
                if (today != _day)
                {
                    _day = today;
                    _salt = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
                }
                return _salt;
            }
        }
    }
}
