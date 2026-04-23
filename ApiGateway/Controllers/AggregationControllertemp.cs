using ApiGateway.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace ApiGateway.Controllers
{
    [ApiController]
    [Route("aggregation")]
    public class AggregationController : ControllerBase
    {
        private readonly HttpClient _httpClient;

        public AggregationController(IHttpClientFactory httpClientFactory)
        {
            _httpClient = httpClientFactory.CreateClient();
        }

        [HttpGet("orderdetails/{id}")]
        public async Task<IActionResult> GetOrderDetails(int id)
        {
            try
            {
                var orderResponse = await _httpClient.GetAsync($"http://orderservice:8080/api/orders/{id}");

                if (!orderResponse.IsSuccessStatusCode)
                {
                    return NotFound($"Order with id {id} not found.");
                }

                var orderJson = await orderResponse.Content.ReadAsStringAsync();
                var order = JsonSerializer.Deserialize<AggregatedOrderDto>(orderJson);

                if (order == null)
                {
                    return StatusCode(500, "Failed to parse order response.");
                }

                var productResponse = await _httpClient.GetAsync($"http://productservice:8080/api/products/{order.ProductId}");

                if (!productResponse.IsSuccessStatusCode)
                {
                    return NotFound($"Product with id {order.ProductId} not found.");
                }

                var productJson = await productResponse.Content.ReadAsStringAsync();
                var product = JsonSerializer.Deserialize<AggregatedProductDto>(productJson);

                if (product == null)
                {
                    return StatusCode(500, "Failed to parse product response.");
                }

                return Ok(new
                {
                    Order = order,
                    Product = product
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Aggregation error: {ex.Message}");
            }
        }
    }
}