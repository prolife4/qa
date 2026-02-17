using System.ComponentModel;

public class ConfigSection
{
    public string Name { get; set; } = string.Empty;
}

public class MainConfig : ConfigSection
{
    public MainConfig() => Name = "Main";
    
    [DisplayName("Application Name")]
    public string AppName { get; set; } = string.Empty;
    
    [DisplayName("Setup Name")]
    public string AppSetupName { get; set; } = string.Empty;
    
    [DisplayName("Version")]
    public string AppVersion { get; set; } = string.Empty;
    
    [DisplayName("Publisher")]
    public string AppPublisher { get; set; } = string.Empty;
    
    [DisplayName("URL")]
    public string AppURL { get; set; } = string.Empty;
    
    [DisplayName("Group Name")]
    public string AppGroupName { get; set; } = string.Empty;
}

public class IconConfig : ConfigSection
{
    public IconConfig() => Name = "Icon";
    
    [DisplayName("Icon File")]
    public string SetupIconFile { get; set; } = string.Empty;
    
    [DisplayName("Background Image")]
    public string SetupImageFile { get; set; } = string.Empty;
}

public class ComponentConfig : ConfigSection
{
    [DisplayName("Enabled")]
    public int Enabled { get; set; } = 0;
    
    [DisplayName("Installer Name")]
    public string? InstallerName { get; set; }
    
    [DisplayName("Source Directory")]
    public string SourceDir { get; set; } = string.Empty;
}

public class IISConfig : ComponentConfig
{
    public IISConfig() => Name = "IIS";
}

public class NetcoreConfig : ComponentConfig
{
    public NetcoreConfig() => Name = "Netcore";
}

public class RuntimeConfig : ComponentConfig
{
    public RuntimeConfig() => Name = "Runtime";
}

public class CudaConfig : ComponentConfig
{
    public CudaConfig() => Name = "Cuda";
    
    [DisplayName("CUDA Update Destination")]
    public string DestCudaUpdate { get; set; } = string.Empty;
}

public class CudaUpdateConfig : ComponentConfig
{
    public CudaUpdateConfig() => Name = "CudaUpdate";
    
    [DisplayName("CUDA Update Destination")]
    public string DestCudaUpdate { get; set; } = string.Empty;
}

public class WebConfig : ComponentConfig
{
    public WebConfig() => Name = "Web";
    
    [DisplayName("API Name")]
    public string WebApiName { get; set; } = string.Empty;
    
    [DisplayName("Default Directory")]
    public string DefaultDir { get; set; } = string.Empty;
    
    [DisplayName("API Port")]
    public int WebApiPort { get; set; } = 50050;
}

public class BinConfig : ComponentConfig
{
    public BinConfig() => Name = "Bin";
    
    [DisplayName("Default Directory")]
    public string DefaultDir { get; set; } = string.Empty;
}

public class WinConsoleConfig : ComponentConfig
{
    public WinConsoleConfig() => Name = "WinConsole";
    
    [DisplayName("Check WinConsole")]
    public int CheckWinConsole { get; set; } = 1;
    
    [DisplayName("Process Name")]
    public string WinConsoleProcessName { get; set; } = string.Empty;
    
    [DisplayName("Directory")]
    public string WinConsoleDir { get; set; } = string.Empty;
    
    [DisplayName("INI File")]
    public string WinConsoleIni { get; set; } = string.Empty;
    
    [DisplayName("Run as Service")]
    public int NeedWinConsoleAsService { get; set; } = 1;
}

public class PgSqlConfig : ComponentConfig
{
    public PgSqlConfig() => Name = "PgSql";
    
    [DisplayName("Server Port")]
    public int PgSqlServerPort { get; set; } = 5432;
    
    [DisplayName("Super User Name")]
    public string PgSqlSuperUserName { get; set; } = "postgres";
    
    [DisplayName("Super User Password")]
    public string PgSqlSuperUserPassword { get; set; } = "postgres";
    
    [DisplayName("User")]
    public string PgSqlUser { get; set; } = "admin";
    
    [DisplayName("Password")]
    public string PgSqlPwd { get; set; } = "admin";
}

public class PgSqlDbConfig : ComponentConfig
{
    public PgSqlDbConfig() => Name = "PgSqlDb";
    
    [DisplayName("Database Name")]
    public string DbName { get; set; } = string.Empty;
}

public class BatBeforeConfig : ComponentConfig
{
    public BatBeforeConfig() => Name = "BatBefore";
}

public class BatAfterConfig : ComponentConfig
{
    public BatAfterConfig() => Name = "BatAter"; // Note: Typo preserved from original ini
}