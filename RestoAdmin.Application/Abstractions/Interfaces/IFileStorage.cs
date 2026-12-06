using System;
using System.Collections.Generic;
using System.Text;

namespace RestoAdmin.Application.Abstractions.Interfaces
{
    public interface IFileStorage
    {
        /// <summary>
        /// Guarda un archivo y devuelve la ruta relativa pública.
        /// La ruta incluye el restaurante: "/images/{tenantId}/{archivo}.jpg".
        /// </summary>
        /// <param name="stream">Stream del archivo</param>
        /// <param name="fileName">Nombre original del archivo</param>
        /// <param name="contentType">Tipo MIME (opcional, para validar)</param>
        /// <returns>Ruta relativa tipo "/images/{tenantId}/abc123.jpg"</returns>
        Task<string> SaveFileAsync(Stream stream, string fileName, string contentType);
    }
}