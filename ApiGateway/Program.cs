using ApiGateway.Models;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);

builder.Services.AddOcelot();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Aggregation endpoint
app.MapGet("/aggregation/orderdetails/{id:int}", async (int id, IHttpClientFactory httpClientFactory) =>
{
    try
    {
        var httpClient = httpClientFactory.CreateClient();

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        var orderResponse = await httpClient.GetAsync($"http://orderservice:8080/api/orders/{id}");
        if (!orderResponse.IsSuccessStatusCode)
        {
            return Results.NotFound($"Order with id {id} not found.");
        }

        var orderJson = await orderResponse.Content.ReadAsStringAsync();
        var order = JsonSerializer.Deserialize<AggregatedOrderDto>(orderJson, jsonOptions);

        if (order == null)
        {
            return Results.Problem("Failed to parse order response.");
        }

        var productResponse = await httpClient.GetAsync($"http://productservice:8080/api/products/{order.ProductId}");
        if (!productResponse.IsSuccessStatusCode)
        {
            return Results.NotFound($"Product with id {order.ProductId} not found.");
        }

        var productJson = await productResponse.Content.ReadAsStringAsync();
        var product = JsonSerializer.Deserialize<AggregatedProductDto>(productJson, jsonOptions);

        if (product == null)
        {
            return Results.Problem("Failed to parse product response.");
        }

        return Results.Ok(new
        {
            Order = order,
            Product = product
        });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Aggregation error: {ex.Message}");
    }
})
.WithName("GetOrderDetails")
.WithTags("Aggregation");

// Only /gateway goes to Ocelot
app.Map("/gateway", gatewayApp =>
{
    gatewayApp.UseOcelot().Wait();
});

app.Run();