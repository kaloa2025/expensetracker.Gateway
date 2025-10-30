using expenseTracker.Gateway.Configuration;
using expenseTracker.Gateway.Services;
using expenseTracker.Gateway.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Polly;
using Polly.Extensions.Http;
using Serilog;
using System.Text;

namespace expenseTracker.Gateway.Extensions
{
    public static class ServiceExtension
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Configuration
            services.Configure<ServiceConfiguration>(configuration.GetSection(ServiceConfiguration.SectionName));
            services.Configure<JwtConfiguration>(configuration.GetSection(JwtConfiguration.SectionName));
            services.Configure<CorsPolicyConfiguration>(configuration.GetSection(CorsPolicyConfiguration.SectionName));

            // Services
            services.AddScoped<IProxyService, ProxyService>();
            services.AddScoped<ITokenValidationService, TokenValidationService>();

            // HTTP Context Accessor
            services.AddHttpContextAccessor();

            return services;
        }

        /// <summary>
        /// Add and configure HTTP clients with Polly retry policies
        /// </summary>
        public static IServiceCollection AddHttpClients(this IServiceCollection services, IConfiguration configuration)
        {
            var serviceConfig = configuration.GetSection(ServiceConfiguration.SectionName).Get<ServiceConfiguration>();

            services.AddHttpClient<ProxyService>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(serviceConfig?.CoreService.Timeout ?? 30);
                client.DefaultRequestHeaders.Add("User-Agent", "ExpenseTracker.Gateway/1.0");
            })
            .AddPolicyHandler(GetRetryPolicy(serviceConfig?.CoreService.RetryCount ?? 3))
            .AddPolicyHandler(GetCircuitBreakerPolicy());

            // Add a separate HTTP client for health checks
            services.AddHttpClient("HealthCheck", client =>
            {
                client.Timeout = TimeSpan.FromSeconds(5);
            });

            return services;
        }

        /// <summary>
        /// Add JWT authentication
        /// </summary>
        public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var jwtConfig = configuration.GetSection(JwtConfiguration.SectionName).Get<JwtConfiguration>();

            if (string.IsNullOrEmpty(jwtConfig?.SecretKey))
            {
                throw new InvalidOperationException("JWT SecretKey is not configured");
            }

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtConfig.SecretKey)),
                    ValidateIssuer = true,
                    ValidIssuer = jwtConfig.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtConfig.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };

                options.Events = new JwtBearerEvents
                {
                    OnAuthenticationFailed = context =>
                    {
                        Log.Warning("JWT Authentication failed: {Error}", context.Exception.Message);
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = context =>
                    {
                        Log.Debug("JWT Token validated for user: {UserId}",
                            context.Principal?.FindFirst("userId")?.Value);
                        return Task.CompletedTask;
                    }
                };
            });

            return services;
        }

        /// <summary>
        /// Add CORS configuration
        /// </summary>
        public static IServiceCollection AddCorsConfiguration(this IServiceCollection services, IConfiguration configuration)
        {
            var corsConfig = configuration.GetSection(CorsPolicyConfiguration.SectionName).Get<CorsPolicyConfiguration>();

            services.AddCors(options =>
            {
                options.AddPolicy(CorsPolicyConfiguration.PolicyName, policy =>
                {
                    policy.WithOrigins(corsConfig?.AllowedOrigins ?? new[] { "http://localhost:4200" })
                          .AllowAnyMethod()
                          .AllowAnyHeader()
                          .AllowCredentials();
                });
            });

            return services;
        }

        /// <summary>
        /// Add Swagger documentation
        /// </summary>
        public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
        {
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "ExpenseTracker Gateway API",
                    Version = "v1",
                    Description = "API Gateway for ExpenseTracker application",
                    Contact = new OpenApiContact
                    {
                        Name = "ExpenseTracker Team",
                        Email = "support@expensetracker.com"
                    }
                });

                // Add JWT authentication to Swagger
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "JWT Authorization header using the Bearer scheme (Example: 'Bearer 12345abcdef')",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer"
                });

                c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });

                // Include XML comments if available
                var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                if (File.Exists(xmlPath))
                {
                    c.IncludeXmlComments(xmlPath);
                }
            });

            return services;
        }

        private static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy(int retryCount)
        {
            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .WaitAndRetryAsync(
                    retryCount,
                    retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                    onRetry: (outcome, timespan, retryCount, context) =>
                    {
                        Log.Warning("Retry {RetryCount} for {Request} in {Delay}ms",
                            retryCount, context.OperationKey, timespan.TotalMilliseconds);
                    });
        }

        private static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy()
        {
            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .CircuitBreakerAsync(
                    handledEventsAllowedBeforeBreaking: 3,
                    durationOfBreak: TimeSpan.FromSeconds(30),
                    onBreak: (result, timespan) =>
                    {
                        Log.Warning("Circuit breaker opened for {Duration}s", timespan.TotalSeconds);
                    },
                    onReset: () =>
                    {
                        Log.Information("Circuit breaker closed");
                    });
        }
    }
}

