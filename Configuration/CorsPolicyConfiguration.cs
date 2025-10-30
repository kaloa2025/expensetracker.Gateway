namespace expenseTracker.Gateway.Configuration
{
    public class CorsPolicyConfiguration
    {
        public const string SectionName = "Cors";
        public const string PolicyName = "DefaultCorsPolicy";

        public string[] AllowedOrigins { get; set; } = Array.Empty<string>();
    }
}
