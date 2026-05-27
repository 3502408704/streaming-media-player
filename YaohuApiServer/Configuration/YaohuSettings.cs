namespace YaohuApiServer.Configuration;

public class YaohuSettings
{
    public string BaseUrl { get; set; } = "https://api.yaohud.cn";
    public string ApiKey { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 15;
}

public class ServerSettings
{
    public int Port { get; set; } = 8910;
}

public class AppConfig
{
    public YaohuSettings YaohuApi { get; set; } = new();
    public ServerSettings Server { get; set; } = new();
}
