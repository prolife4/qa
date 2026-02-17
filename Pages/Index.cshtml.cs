using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class IndexModel : PageModel
{
    private readonly ILogger<IndexModel> _logger;
    private readonly IniFileService _iniFileService;

    public MainConfig MainConfig { get; set; } = new MainConfig();
    public IconConfig IconConfig { get; set; } = new IconConfig();
    public List<ComponentConfig> Components { get; set; } = new List<ComponentConfig>();

    public IndexModel(ILogger<IndexModel> logger, IniFileService iniFileService)
    {
        _logger = logger;
        _iniFileService = iniFileService;
    }

    public void OnGet()
    {
        // Load existing configuration if it exists
        var configPath = Path.Combine(Directory.GetCurrentDirectory(), "iss.include.ini");
        if (System.IO.File.Exists(configPath))
        {
            var sections = _iniFileService.ParseIniFile(configPath);
            MainConfig = _iniFileService.MapToConfig<MainConfig>(sections);
            IconConfig = _iniFileService.MapToConfig<IconConfig>(sections);
            
            // Initialize all components
            Components = new List<ComponentConfig>
            {
                _iniFileService.MapToConfig<IISConfig>(sections),
                _iniFileService.MapToConfig<NetcoreConfig>(sections),
                _iniFileService.MapToConfig<RuntimeConfig>(sections),
                _iniFileService.MapToConfig<CudaConfig>(sections),
                _iniFileService.MapToConfig<CudaUpdateConfig>(sections),
                _iniFileService.MapToConfig<WebConfig>(sections),
                _iniFileService.MapToConfig<BinConfig>(sections),
                _iniFileService.MapToConfig<WinConsoleConfig>(sections),
                _iniFileService.MapToConfig<PgSqlConfig>(sections),
                _iniFileService.MapToConfig<PgSqlDbConfig>(sections),
                _iniFileService.MapToConfig<BatBeforeConfig>(sections),
                _iniFileService.MapToConfig<BatAfterConfig>(sections)
            };
        }
        else
        {
            // Initialize with default values
            Components = new List<ComponentConfig>
            {
                new IISConfig(),
                new NetcoreConfig { Enabled = 1, InstallerName = "dotnet-hosting-8.0.8-win.exe", SourceDir = @"src\dist" },
                new RuntimeConfig(),
                new CudaConfig(),
                new CudaUpdateConfig(),
                new WebConfig(),
                new BinConfig(),
                new WinConsoleConfig(),
                new PgSqlConfig { Enabled = 1, InstallerName = "postgresql-18.1-2-windows-x64.exe", SourceDir = @"src\dist", PgSqlServerPort = 5438, PgSqlSuperUserName = "postgres", PgSqlSuperUserPassword = "postgres", PgSqlUser = "admin", PgSqlPwd = "admin" },
                new PgSqlDbConfig { Enabled = 1, DbName = "vmxhsedb", InstallerName = "db_init.sql", SourceDir = @"src\scripts" },
                new BatBeforeConfig(),
                new BatAfterConfig()
            };
        }
    }

    public IActionResult OnPost()
    {
        // Update configurations from form data
        var sections = new Dictionary<string, Dictionary<string, string>>();
        
        // Update main and icon configs
        _iniFileService.UpdateIniSections(MainConfig, sections);
        _iniFileService.UpdateIniSections(IconConfig, sections);
        
        // Update components based on form submission
        var enabledComponents = Request.Form["EnabledComponents"];
        
        foreach(var component in Components)
        {
            if (enabledComponents.Contains(component.Name))
            {
                // Component is enabled, make sure it's set to enabled
                var comp = (ComponentConfig)Activator.CreateInstance(component.GetType());
                // Copy properties from the submitted form
                var props = component.GetType().GetProperties();
                foreach(var prop in props)
                {
                    if(prop.CanRead && prop.CanWrite)
                    {
                        var value = prop.GetValue(component);
                        prop.SetValue(comp, value);
                    }
                }
                comp.Enabled = 1;
                _iniFileService.UpdateIniSections(comp, sections);
            }
            else
            {
                // Component is disabled, ensure it's marked as disabled
                var comp = (ComponentConfig)Activator.CreateInstance(component.GetType());
                // Copy properties except Enabled
                var props = component.GetType().GetProperties();
                foreach(var prop in props)
                {
                    if(prop.Name != "Enabled" && prop.CanRead && prop.CanWrite)
                    {
                        var value = prop.GetValue(component);
                        prop.SetValue(comp, value);
                    }
                }
                comp.Enabled = 0;
                _iniFileService.UpdateIniSections(comp, sections);
            }
        }
        
        // Write the updated configuration to file
        var configPath = Path.Combine(Directory.GetCurrentDirectory(), "iss.include.ini");
        _iniFileService.WriteIniFile(sections, configPath);
        
        TempData["SuccessMessage"] = "Configuration saved successfully!";
        return RedirectToPage();
    }

    public bool IsInstallerComponent(ComponentConfig component)
    {
        return component.GetType().Name != "WebConfig" && component.GetType().Name != "BinConfig";
    }

    public bool IsFolderComponent(ComponentConfig component)
    {
        return component.GetType().Name == "WebConfig" || component.GetType().Name == "BinConfig";
    }
}
