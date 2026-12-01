using Microsoft.AspNetCore.Mvc;
using Azure.Messaging.ServiceBus;
using System.Text.Json;
using myapplication.Configuration;

namespace myapplication.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProduceQueueController : ControllerBase
    {
        private readonly ILogger<ProduceQueueController> _logger;
        private readonly IKeyVaultConfigurationService _configService;
        private const string QueueName = "myqueue";

        public ProduceQueueController(
            ILogger<ProduceQueueController> logger,
            IKeyVaultConfigurationService configService)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _configService = configService ?? throw new ArgumentNullException(nameof(configService));
        }

        [HttpPost("AddMessage")]
        public async Task<IActionResult> AddMessage([FromBody] JsonElement jsonMessage)
        {
            try
            {
                if (jsonMessage.ValueKind == JsonValueKind.Undefined || jsonMessage.ValueKind == JsonValueKind.Null)
                {
                    _logger.LogWarning("JSON message is null or undefined");
                    return BadRequest(new { error = "JSON message cannot be null or empty" });
                }

                string messageContent = jsonMessage.GetRawText();

                if (string.IsNullOrWhiteSpace(messageContent))
                {
                    _logger.LogWarning("JSON message is empty");
                    return BadRequest(new { error = "JSON message cannot be empty" });
                }

                // Get connection string from centralized configuration service
                var connectionString = _configService.GetServiceBusConnectionString();

                await using var client = new ServiceBusClient(connectionString);
                ServiceBusSender sender = client.CreateSender(QueueName);

                var message = new ServiceBusMessage(messageContent)
                {
                    ContentType = "application/json"
                };

                await sender.SendMessageAsync(message);

                _logger.LogInformation("Message sent to Service Bus queue '{QueueName}' successfully. Message: {Message}", QueueName, messageContent);

                return Ok(new { message = "Message sent to Service Bus successfully", queueName = QueueName });
            }
            catch (Azure.Messaging.ServiceBus.ServiceBusException ex)
            {
                _logger.LogError(ex, "Service Bus error occurred while sending message to queue");
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { error = $"Service Bus error: {ex.Message}" });
            }
            catch (ArgumentException ex)
            {
                _logger.LogError(ex, "Invalid argument while sending message to Service Bus");
                return BadRequest(new { error = $"Invalid argument: {ex.Message}" });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogError(ex, "Configuration error while accessing Service Bus connection string");
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { error = "Service Bus connection string is not configured" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while sending message to Service Bus");
                return StatusCode(StatusCodes.Status500InternalServerError,
                    new { error = "An unexpected error occurred while processing the request" });
            }
        }
    }
}
