using Microsoft.AspNetCore.Mvc;

namespace myapplication.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BlobsController : ControllerBase
    {
        private readonly ILogger<BlobsController> _logger;
        public BlobsController(ILogger<BlobsController> logger) => _logger = logger;

        public record BlobPayload(string FileName, string Content);

        [HttpPost]
        public IActionResult Post([FromBody] BlobPayload payload)
        {
            _logger.LogInformation("Blob received: {FileName}, Content: {Content}",
                payload.FileName, payload.Content);
            return Ok();
        }
    }
}
