namespace ECommerce.Domain.Settings;

/// <summary>
/// One site-wide setting stored as a key/value pair (e.g. "theme.brandColor").
/// Key/value keeps new settings a code-only change — no migration per setting.
/// </summary>
public sealed class SiteSetting
{
    public const int KeyMaxLength = 100;
    public const int ValueMaxLength = 2000;

    private SiteSetting()
    {
    }

    public SiteSetting(string key, string value)
    {
        Key = key;
        Value = value;
    }

    public string Key { get; private set; } = string.Empty;
    public string Value { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; set; }

    public void SetValue(string value) => Value = value;
}
