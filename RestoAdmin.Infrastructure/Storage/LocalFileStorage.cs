using Microsoft.Extensions.Options;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Abstractions.Services;
using System;
using System.Collections.Generic;

namespace RestoAdmin.Infrastructure.Storage
{
    /// <summary>
    /// Guarda las imágenes en disco, **una carpeta por restaurante**:
    /// <c>{BasePath}/{tenantId}/{guid}.ext</c>.
    ///
    /// Por qué: antes todas caían en la raíz de la misma carpeta. Eso no filtraba
    /// información por sí solo (las URLs son GUIDs), pero impedía razonar sobre
    /// "las imágenes de este restaurante" y hacía imposible aplicar permisos,
    /// borrado por tenant o migrar a S3 con prefijo. Con carpeta propia, todo eso
    /// queda a un cambio de distancia.
    ///
    /// Las imágenes antiguas siguen en la raíz y sus URLs siguen funcionando; no se
    /// mueven en caliente para no romper el catálogo actual.
    /// </summary>
    public class LocalFileStorage : IFileStorage
    {
        private readonly string _basePath;
        private readonly string _requestPath; // ej: "/images"
        private readonly ITenantProvider _tenantProvider;

        // Extensiones de imagen permitidas (muy básico, mejora con magic numbers)
        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp"
        };

        public LocalFileStorage(IOptions<StorageSettings> options, ITenantProvider tenantProvider)
        {
            // Configuración desde appsettings.json (ver más abajo)
            _basePath = options.Value.BasePath;
            _requestPath = options.Value.RequestPath;
            _tenantProvider = tenantProvider;
        }

        private static readonly Dictionary<string, byte[]> ImageMagicNumbers = new()
        {
            { ".jpg", new byte[] { 0xFF, 0xD8, 0xFF } },
            { ".jpeg", new byte[] { 0xFF, 0xD8, 0xFF } },
            { ".png", new byte[] { 0x89, 0x50, 0x4E, 0x47 } },
            { ".gif", new byte[] { 0x47, 0x49, 0x46, 0x38 } },
            { ".webp", new byte[] { 0x52, 0x49, 0x46, 0x46 } }
        };

        private bool IsValidImage(Stream stream, string extension)
        {
            if (!ImageMagicNumbers.TryGetValue(extension.ToLowerInvariant(), out var magicBytes))
                return false;

            var header = new byte[magicBytes.Length];
            int bytesRead = stream.Read(header, 0, magicBytes.Length);
            stream.Position = 0; // Importante: resetear el stream para luego guardarlo
            return bytesRead == magicBytes.Length && header.SequenceEqual(magicBytes);
        }

        public async Task<string> SaveFileAsync(Stream stream, string fileName, string contentType)
        {
            // 1. Validar extensión
            string extension = Path.GetExtension(fileName);
            if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
                throw new InvalidOperationException("Extensión de archivo no permitida.");

            // 2. Validar magic numbers
            if (!IsValidImage(stream, extension))
                throw new InvalidOperationException("El archivo no es una imagen válida o su contenido no coincide con la extensión.");

            // 3. Resolver el restaurante. Falla cerrado: sin tenant no se guarda nada,
            //    para no dejar archivos que después nadie puede atribuir ni borrar.
            var tenantId = _tenantProvider.TenantId;
            if (!_tenantProvider.IsResolved || tenantId is null || tenantId == Guid.Empty)
                throw new InvalidOperationException(
                    "No se puede guardar una imagen sin tenant resuelto.");

            var tenantFolder = tenantId.Value.ToString();

            // 4. Generar un nombre único y sanitizado
            string safeFileName = $"{Guid.NewGuid()}{extension}";

            // 5. Asegurar que la carpeta del restaurante exista
            string uploadDir = Path.Combine(_basePath, tenantFolder);
            Directory.CreateDirectory(uploadDir);

            string fullPath = Path.Combine(uploadDir, safeFileName);

            // 6. Guardar el archivo en disco
            using (var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
            {
                await stream.CopyToAsync(fileStream);
            }

            // 7. Devolver la ruta pública (ajustada al middleware de archivos estáticos)
            return $"{_requestPath}/{tenantFolder}/{safeFileName}";
        }
    }

    // Clase de configuración (puedes ponerla en la misma capa o en Application)
    public class StorageSettings
    {
        public string BasePath { get; set; } = string.Empty;
        public string RequestPath { get; set; } = "/images";
    }
}
