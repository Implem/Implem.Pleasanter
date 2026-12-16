namespace Implem.ParameterAccessor.Parts
{
    public class Telemetry
    {
        public bool Enabled;
        public bool MetricsEnabled;
        public bool LogsEnabled;
        public bool TracesEnabled;
        public string? ServiceName;
        public string? ResourceAttributes;
        public bool UseGrpc;
        public string Endpoint;
        public string? MetricsPath;
        public string? LogsPath;
        public string? TracesPath;
    }
}