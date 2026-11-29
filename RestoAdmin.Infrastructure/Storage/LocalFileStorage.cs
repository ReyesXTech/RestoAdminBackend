using Microsoft.Extensions.Options;
using RestoAdmin.Application.Abstractions.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace RestoAdmin.Infrastructure.Storage
{
    public class LocalFileStorage : IFileStorage
    {
        private readonly string _basePath;
        private readonly string _requestPath; // ej: "/images"

        // Extensiones de imagen permitidas (muy básico, mejora con magic numbers)
        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".gif", ".webp"
        };

        public LocalFileStorage(IOptions<StorageSettings> options)
        {
            // Configuración desde appsettings.json (ver más abajo)
            _basePath = options.Value.BasePath;
            _requestPath = options.Value.RequestPath;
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

            // 3. Generar un nombre único y sanitizado
            string sanitizedBase = Path.GetFileNameWithoutExtension(fileName)
                                     .Replace(" ", "-")
                                     .Replace("..", ""); // muy básico, puedes usar regex
            string safeFileName = $"{Guid.NewGuid()}{extension}";

            // 4. Asegurar que la carpeta exista
            string uploadDir = _basePath;
            if (!Directory.Exists(uploadDir))
                Directory.CreateDirectory(uploadDir);

            string fullPath = Path.Combine(uploadDir, safeFileName);

            // 5. Guardar el archivo en disco
            using (var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
            {
                await stream.CopyToAsync(fileStream);
            }

            // 6. Devolver la ruta pública (ajustada al middleware de archivos estáticos)
            return $"{_requestPath}/{safeFileName}";
        }
    }

    // Clase de configuración (puedes ponerla en la misma capa o en Application)
    public class StorageSettings
    {
        public string BasePath { get; set; } = string.Empty;
        public string RequestPath { get; set; } = "/images";
    }
}
