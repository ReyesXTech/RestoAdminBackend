using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RestoAdmin.Application.Abstractions.Interfaces;
using RestoAdmin.Application.Commons.Models;

namespace RestoAdmin.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ImagesController : ControllerBase
    {
        private readonly IFileStorage _fileStorage;
        private const long MaxFileSize = 5 * 1024 * 1024; // 5 MB

        public ImagesController(IFileStorage fileStorage)
        {
            _fileStorage = fileStorage;
        }

        [HttpPost("upload")]
        [RequestSizeLimit(MaxFileSize)]
        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
        public async Task<IActionResult> UploadImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest("No se ha proporcionado ningún archivo.");

            if (file.Length > MaxFileSize)
                return BadRequest($"El archivo excede el tamaño máximo de {MaxFileSize / 1024 / 1024} MB.");

            // Validación adicional del tipo MIME (si lo deseas)
            var allowedMimeTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
            if (!allowedMimeTypes.Contains(file.ContentType.ToLower()))
                return BadRequest("Tipo de archivo no permitido.");

            try
            {
                await using var stream = file.OpenReadStream();
                string relativeUrl = await _fileStorage.SaveFileAsync(
                    stream, file.FileName, file.ContentType);

                var response = new ImageUploadResponseDto { ImageUrl = relativeUrl };

                // Aquí puedes guardar la ruta en tu base de datos si es necesario
                // await _miRepositorio.GuardarImagenAsync(relativeUrl);

                return Ok(response);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception)
            {
                return StatusCode(500, "Error interno al guardar la imagen.");
            }
        }
    }
}
