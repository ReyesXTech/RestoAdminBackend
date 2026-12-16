using Microsoft.Extensions.Options;
using RestoAdmin.Infrastructure.Services;
using RestoAdmin.Infrastructure.Storage;

namespace RestoAdmin.UnitTests;

/// <summary>
/// El storage debe separar físicamente las imágenes por restaurante. No es solo
/// orden: es el requisito para poder aplicar permisos, borrado por tenant o mover
/// a S3 con prefijo sin tocar el código de negocio.
/// </summary>
public class LocalFileStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(
        Path.GetTempPath(),
        "restoadmin-storage-tests-" + Guid.NewGuid().ToString("N"));

    private LocalFileStorage CreateStorage(TenantContext tenantContext) =>
        new(
            Options.Create(new StorageSettings { BasePath = _root, RequestPath = "/images" }),
            tenantContext);

    /// <summary>Cabecera PNG válida + relleno. El validador solo mira los magic numbers.</summary>
    private static MemoryStream FakePng() =>
        new(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x01, 0x02, 0x03 });

    private static TenantContext Tenant(Guid id)
    {
        var context = new TenantContext();
        context.Begin(id);
        return context;
    }

    [Fact]
    public async Task GuardaDentroDeLaCarpetaDelTenant()
    {
        var tenantId = Guid.NewGuid();
        using var context = Tenant(tenantId);

        var url = await CreateStorage(context).SaveFileAsync(FakePng(), "foto.png", "image/png");

        Assert.StartsWith($"/images/{tenantId}/", url);

        var expected = Path.Combine(_root, tenantId.ToString(), Path.GetFileName(url));
        Assert.True(File.Exists(expected), $"No se creó el archivo en {expected}");
    }

    [Fact]
    public async Task DosTenants_NoCompartenCarpeta()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        string urlA, urlB;
        using (var ctxA = Tenant(tenantA))
            urlA = await CreateStorage(ctxA).SaveFileAsync(FakePng(), "a.png", "image/png");

        using (var ctxB = Tenant(tenantB))
            urlB = await CreateStorage(ctxB).SaveFileAsync(FakePng(), "b.png", "image/png");

        Assert.Contains($"/images/{tenantA}/", urlA);
        Assert.Contains($"/images/{tenantB}/", urlB);
        Assert.NotEqual(urlA, urlB);

        Assert.True(Directory.Exists(Path.Combine(_root, tenantA.ToString())));
        Assert.True(Directory.Exists(Path.Combine(_root, tenantB.ToString())));
    }

    [Fact]
    public async Task SinTenant_LanzaYNoGuardaNada()
    {
        using var context = new TenantContext(); // sin Begin()

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateStorage(context).SaveFileAsync(FakePng(), "foto.png", "image/png"));

        Assert.False(Directory.Exists(_root) && Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories).Any());
    }

    [Fact]
    public async Task ExtensionNoPermitida_Lanza()
    {
        using var context = Tenant(Guid.NewGuid());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateStorage(context).SaveFileAsync(FakePng(), "virus.exe", "application/octet-stream"));
    }

    [Fact]
    public async Task ContenidoQueNoEsImagen_Lanza()
    {
        using var context = Tenant(Guid.NewGuid());
        var notAnImage = new MemoryStream(new byte[] { 0x4D, 0x5A, 0x00, 0x00, 0x00 }); // cabecera "MZ" (exe)

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateStorage(context).SaveFileAsync(notAnImage, "foto.png", "image/png"));
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, recursive: true);
        }
        catch
        {
            // Limpieza best-effort: no debe hacer fallar un test.
        }
    }
}
