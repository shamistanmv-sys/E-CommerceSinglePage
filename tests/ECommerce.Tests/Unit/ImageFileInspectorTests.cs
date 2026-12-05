using System.Text;
using ECommerce.Application.Common.Exceptions;
using ECommerce.Application.Common.Files;

namespace ECommerce.Tests.Unit;

public sealed class ImageFileInspectorTests
{
    private const long MaxSize = 5 * 1024 * 1024;

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 1, 2, 3];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0, 1];
    private static readonly byte[] Webp = [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBP"u8, 1, 2];

    private static UploadedFile File(string name, byte[] content) => new(name, content.Length, new MemoryStream(content));

    [Theory]
    [InlineData("photo.png", ".png")]
    [InlineData("photo.PNG", ".png")]
    public async Task Accepts_png(string name, string expected) =>
        Assert.Equal(expected, await ImageFileInspector.ValidateAsync(File(name, Png), MaxSize, CancellationToken.None));

    [Fact]
    public async Task Accepts_jpeg_with_jpeg_extension() =>
        Assert.Equal(".jpg", await ImageFileInspector.ValidateAsync(File("a.jpeg", Jpeg), MaxSize, CancellationToken.None));

    [Fact]
    public async Task Accepts_webp() =>
        Assert.Equal(".webp", await ImageFileInspector.ValidateAsync(File("a.webp", Webp), MaxSize, CancellationToken.None));

    [Fact]
    public async Task Rejects_disallowed_extension() =>
        await Assert.ThrowsAsync<InvalidFileException>(() =>
            ImageFileInspector.ValidateAsync(File("evil.svg", Encoding.UTF8.GetBytes("<svg onload=alert(1)>")), MaxSize, CancellationToken.None));

    [Fact]
    public async Task Rejects_renamed_file_with_wrong_signature() =>
        await Assert.ThrowsAsync<InvalidFileException>(() =>
            ImageFileInspector.ValidateAsync(File("script.png", Encoding.UTF8.GetBytes("MZ fake executable")), MaxSize, CancellationToken.None));

    [Fact]
    public async Task Rejects_extension_content_mismatch() =>
        await Assert.ThrowsAsync<InvalidFileException>(() =>
            ImageFileInspector.ValidateAsync(File("photo.png", Jpeg), MaxSize, CancellationToken.None));

    [Fact]
    public async Task Rejects_too_large_file()
    {
        var ex = await Assert.ThrowsAsync<InvalidFileException>(() =>
            ImageFileInspector.ValidateAsync(File("big.png", Png), maxSizeBytes: 4, CancellationToken.None));
        Assert.True(ex.TooLarge);
    }

    [Fact]
    public async Task Stream_is_rewound_after_validation()
    {
        var file = File("a.png", Png);
        await ImageFileInspector.ValidateAsync(file, MaxSize, CancellationToken.None);
        Assert.Equal(0, file.Content.Position);
    }
}
