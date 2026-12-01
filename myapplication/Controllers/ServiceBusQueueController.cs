using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace myapplication.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ServiceBusQueueController : ControllerBase
    {
        private readonly ILogger<ServiceBusQueueController> _logger;

        public ServiceBusQueueController(ILogger<ServiceBusQueueController> logger) =>
            _logger = logger;

        [HttpPost("AzQueueData")]
        public IActionResult AzQueueData([FromBody] JsonElement jsonContent)
        {
            try
            {
                if (jsonContent.ValueKind == JsonValueKind.Undefined || jsonContent.ValueKind == JsonValueKind.Null)
                {
                    _logger.LogWarning("JSON content is null or undefined");
                    return BadRequest("JSON content cannot be null or empty");
                }

                // Convert JsonElement to string for parsing
                string jsonString = jsonContent.GetRawText();

                if (string.IsNullOrWhiteSpace(jsonString))
                {
                    _logger.LogWarning("JSON content is empty");
                    return BadRequest("JSON content cannot be empty");
                }

                using (var jsonDoc = JsonDocument.Parse(jsonString))
                {
                    var root = jsonDoc.RootElement;
                    _logger.LogInformation("Parsed JSON content from Service Bus Queue");

                    EnumerateJsonElements(root, string.Empty);
                }

                return Ok(new { message = "JSON parsed and logged successfully" });
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Invalid JSON format in AzQueueData");
                return BadRequest($"Invalid JSON format: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while processing AzQueueData");
                return StatusCode(StatusCodes.Status500InternalServerError, 
                    new { error = "An error occurred while processing the request" });
            }
        }

        private void EnumerateJsonElements(JsonElement element, string parentKey)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (var property in element.EnumerateObject())
                    {
                        string key = string.IsNullOrEmpty(parentKey) 
                            ? property.Name 
                            : $"{parentKey}.{property.Name}";

                        if (property.Value.ValueKind == JsonValueKind.Object || 
                            property.Value.ValueKind == JsonValueKind.Array)
                        {
                            EnumerateJsonElements(property.Value, key);
                        }
                        else
                        {
                            LogKeyValue(key, property.Value);
                        }
                    }
                    break;

                case JsonValueKind.Array:
                    int index = 0;
                    foreach (var item in element.EnumerateArray())
                    {
                        string key = $"{parentKey}[{index}]";

                        if (item.ValueKind == JsonValueKind.Object || 
                            item.ValueKind == JsonValueKind.Array)
                        {
                            EnumerateJsonElements(item, key);
                        }
                        else
                        {
                            LogKeyValue(key, item);
                        }
                        index++;
                    }
                    break;

                default:
                    LogKeyValue(parentKey, element);
                    break;
            }
        }

        private void LogKeyValue(string key, JsonElement value)
        {
            string valueStr = value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                JsonValueKind.Null => "null",
                _ => value.GetRawText()
            };

            _logger.LogInformation("Key: {Key}, Value: {Value}", key, valueStr);
        }
    }
}
