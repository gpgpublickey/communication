using Microsoft.AspNetCore.Mvc;
using Polly.CircuitBreaker;

namespace Gateway.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class WeatherForecastController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<WeatherForecastController> _logger;

        public WeatherForecastController(ILogger<WeatherForecastController> logger, IHttpClientFactory httpClientFactory)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
        }

        [HttpGet(Name = "GetWeatherForecast")]  
        public async Task<IEnumerable<WeatherForecast>> Get()
        {
            using var client= _httpClientFactory.CreateClient("MyClient");
            client.BaseAddress = new Uri("https://localhost:7253");
            var result = await client.GetFromJsonAsync<IEnumerable<WeatherForecast>>("/WeatherForecast");

            return result;
        }

        [HttpGet("test-bulkhead")]
        public async Task<IActionResult> TestBulkhead()
        {
            var tasks = new List<Task>();
            for (int i = 0; i < 10; i++) // Lanza 10 solicitudes concurrentes
            {
                tasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        using var client = _httpClientFactory.CreateClient("MyClient");
                        client.BaseAddress = new Uri("https://localhost:7253");
                        var result = await client.GetAsync("/WeatherForecast");
                        _logger.LogInformation($"Status: {result.StatusCode}");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError($"Error: {ex.Message}");
                    }
                }));
            }
            await Task.WhenAll(tasks);
            return Ok("Check logs for errors");
        }

        [HttpGet("test-circuit")]
        public async Task<IActionResult> TestCircuitBreaker()
        {
            // Realiza solicitudes a una URL que devuelve 500 para probar el circuito
            for (int i = 0; i < 1000; i++)
            {
                try
                {
                    using var client = _httpClientFactory.CreateClient
                        ("MyClient");
                    client.BaseAddress = new Uri("https://localhost:7253");
                    var result = await client.GetAsync("/WeatherForecast/error");
                    _logger.LogInformation($"Status: {result.StatusCode}");
                }
                catch (BrokenCircuitException ex)
                {
                    _logger.LogError($"Circuit is open: {ex.Message}");
                }
            }

            return Ok("Check logs for errors");
        }

        [HttpGet("service-discovery")]
        public async Task<IActionResult> TestServiceDiscovery()
        {
            using var client = _httpClientFactory.CreateClient
                ("MyClient");
            client.BaseAddress = new Uri("https://service1");
            var result = await client.GetAsync("/WeatherForecast");
            _logger.LogInformation($"Status: {result.StatusCode}");

            return Ok();
        }
    }
}
