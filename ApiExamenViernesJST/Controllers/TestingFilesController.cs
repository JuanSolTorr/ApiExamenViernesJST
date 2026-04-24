using Microsoft.AspNetCore.Mvc;

namespace ApiExamenViernesJST.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TestingfilesController : ControllerBase // Asegúrate que el nombre coincide con la URL
    {
        private readonly IWebHostEnvironment env;

        public TestingfilesController(IWebHostEnvironment env)
        {
            this.env = env;
        }

        // SOLUCIÓN AL 404: Añadimos "images" para que la ruta sea api/testingfiles/images
        [HttpGet("images")]
        public ActionResult<List<FileInfoResponse>> GetFotos()
        {
            string rootPath = this.env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            string carpetaImages = Path.Combine(rootPath, "images");

            // Si no hay carpeta, devolvemos una lista vacía de nuestro nuevo modelo
            if (!Directory.Exists(carpetaImages))
            {
                return Ok(new List<FileInfoResponse>());
            }

            string[] archivosFisicos = Directory.GetFiles(carpetaImages);

            // Creamos la lista tipada
            List<FileInfoResponse> listaFotos = new List<FileInfoResponse>();

            foreach (string rutaArchivo in archivosFisicos)
            {
                string nombreArchivo = Path.GetFileName(rutaArchivo);
                string urlWeb = $"{Request.Scheme}://{Request.Host}/images/{nombreArchivo}";

                // Llenamos el objeto con los datos
                listaFotos.Add(new FileInfoResponse
                {
                    FileName = nombreArchivo,
                    UrlPath = urlWeb
                });
            }

            // Devolvemos la lista. .NET la transformará en el JSON exacto que espera Angular
            return Ok(listaFotos);
        }

        // SOLUCIÓN AL 415: Quitamos el [Consumes] para ser más flexibles
        [HttpPost]
        public async Task<ActionResult> SubirFoto()
        {
            try
            {
                using StreamReader reader = new StreamReader(Request.Body);
                string body = await reader.ReadToEndAsync();

                if (string.IsNullOrWhiteSpace(body)) return BadRequest("Petición vacía.");

                string base64Data = "";
                string nombreArchivoOriginal = "";

                // 1. Intentamos parsear el JSON para buscar el archivo y su nombre
                try
                {
                    using var jsonDoc = System.Text.Json.JsonDocument.Parse(body);
                    var root = jsonDoc.RootElement;

                    foreach (var prop in root.EnumerateObject())
                    {
                        string nombreProp = prop.Name.ToLower();

                        // Buscamos el contenido de la imagen (el texto largo)
                        if (prop.Value.ValueKind == System.Text.Json.JsonValueKind.String && prop.Value.GetString().Length > 100)
                        {
                            base64Data = prop.Value.GetString();
                        }

                        // Buscamos el nombre del archivo en propiedades comunes
                        if (nombreProp.Contains("filename") || nombreProp == "name" || nombreProp == "nombre" || nombreProp == "title")
                        {
                            nombreArchivoOriginal = prop.Value.GetString();
                        }
                    }
                }
                catch
                {
                    // Si no es JSON, asumimos que el body entero es el Base64
                    base64Data = body;
                }

                // 2. Si no encontramos el nombre en el JSON, lo buscamos en los Headers
                if (string.IsNullOrEmpty(nombreArchivoOriginal))
                {
                    nombreArchivoOriginal = Request.Headers["X-File-Name"].ToString();
                }

                // 3. Limpieza del Base64
                if (base64Data.Contains("base64,"))
                    base64Data = base64Data.Substring(base64Data.IndexOf("base64,") + 7);

                base64Data = base64Data.Replace("\"", "").Trim();
                byte[] imageBytes = Convert.FromBase64String(base64Data);

                // 4. Determinar el nombre final
                // Si encontramos un nombre, lo usamos. Si no, usamos un GUID por seguridad.
                string fileName = !string.IsNullOrEmpty(nombreArchivoOriginal)
                                  ? nombreArchivoOriginal
                                  : Guid.NewGuid().ToString() + ".jpg";

                // 5. Guardado
                string rootPath = this.env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
                string carpetaImages = Path.Combine(rootPath, "images");
                Directory.CreateDirectory(carpetaImages);

                string path = Path.Combine(carpetaImages, fileName);
                await System.IO.File.WriteAllBytesAsync(path, imageBytes);

                string urlGenerada = $"{Request.Scheme}://{Request.Host}/images/{fileName}";

                return Ok(new { mensaje = "Foto subida", url = urlGenerada });
            }
            catch (Exception ex)
            {
                return BadRequest($"Error: {ex.Message}");
            }
        }
        public class FileInfoResponse
        {
            public string FileName { get; set; }
            public string UrlPath { get; set; }
        }
    }

}
