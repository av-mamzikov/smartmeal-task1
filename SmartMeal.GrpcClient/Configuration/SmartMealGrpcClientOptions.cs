namespace SmartMeal.GrpcClient.Configuration;

public sealed class SmartMealGrpcClientOptions
{
    public const string SectionName = "Server:Grpc";

    public string Address { get; set; } = string.Empty;
}
