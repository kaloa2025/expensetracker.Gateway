namespace expenseTracker.Gateway.Configuration
{
    public class ServiceConfiguration
    {
        public const string SectionName = "Services";
        public CoreServiceConfig CoreService { get; set; } = new();
    }

    public class CoreServiceConfig
    {
        public string BaseUrl { get; set; } = string.Empty;
        public int Timeout { get; set; } = 30;
        public int RetryCount { get; set; } = 3;
    }
}
