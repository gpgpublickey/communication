
using System.Collections;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Extensions;
using Polly;
using Polly.Extensions.Http;

namespace Gateway
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddControllers();
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
            builder.Services
                .AddServiceDiscovery(opt => opt.AllowAllSchemes = true)
                .ConfigureHttpClientDefaults(http => {
                    http.AddServiceDiscovery();
                });
            var bulkheadPolicy = Policy.BulkheadAsync<HttpResponseMessage>(1, 0,
                onBulkheadRejectedAsync: context =>
                {
                    Console.WriteLine("Bulkhead limit reached");
                    return Task.CompletedTask;
                });

            builder.Services.AddHttpClient("MyClient")
                .SetHandlerLifetime(TimeSpan.FromMinutes(5))
                .AddPolicyHandler(HttpPolicyExtensions.HandleTransientHttpError()
                    .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.NotFound)
                    .WaitAndRetryAsync(6, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))))
                .AddPolicyHandler(bulkheadPolicy)
                .AddPolicyHandler(HttpPolicyExtensions.HandleTransientHttpError()
                    .CircuitBreakerAsync(2, TimeSpan.FromSeconds(5)));
            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}
