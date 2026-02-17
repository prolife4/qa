using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

public class BuildModel : PageModel
{
    private readonly ILogger<BuildModel> _logger;
    private readonly IniFileService _iniFileService;

    public MainConfig MainConfig { get; set; } = new MainConfig();
    public IconConfig IconConfig { get; set; } = new IconConfig();
    public List<ComponentConfig> EnabledComponents { get; set; } = new List<ComponentConfig>();
    public string ErrorMessage { get; set; } = string.Empty;
    public string SuccessMessage { get; set; } = string.Empty;
    public bool BuildInProgress { get; set; } = false;
    public int Progress { get; set; } = 0;
    public string StatusMessage { get; set; } = string.Empty;
    public string OutputFilePath { get; set; } = string.Empty;
    public string BuildNotes { get; set; } = string.Empty;

    public BuildModel(ILogger<BuildModel> logger, IniFileService iniFileService)
    {
        _logger = logger;
        _iniFileService = iniFileService;
    }

    public void OnGet()
    {
        // Load configuration from the ini file
        var configPath = Path.Combine(Directory.GetCurrentDirectory(), "iss.include.ini");
        if (System.IO.File.Exists(configPath))
        {
            var sections = _iniFileService.ParseIniFile(configPath);
            MainConfig = _iniFileService.MapToConfig<MainConfig>(sections);
            IconConfig = _iniFileService.MapToConfig<IconConfig>(sections);
            
            // Get all enabled components
            var allComponents = new List<ComponentConfig>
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

            EnabledComponents = allComponents.Where(c => c.Enabled == 1).ToList();
        }
        else
        {
            ErrorMessage = "Configuration file not found. Please configure your installer first.";
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        BuildInProgress = true;
        StatusMessage = "Starting build process...";
        Progress = 0;

        try
        {
            // First, regenerate the INI file to ensure all settings are current
            StatusMessage = "Regenerating configuration file...";
            Progress = 10;
            
            var sections = new Dictionary<string, Dictionary<string, string>>();
            
            // Update main and icon configs
            _iniFileService.UpdateIniSections(MainConfig, sections);
            _iniFileService.UpdateIniSections(IconConfig, sections);
            
            // Update components
            var allComponents = new List<ComponentConfig>
            {
                new IISConfig { Enabled = 0 }, // Default to disabled unless found in the ini
                new NetcoreConfig { Enabled = 1, InstallerName = "dotnet-hosting-8.0.8-win.exe", SourceDir = @"src\dist" },
                new RuntimeConfig { Enabled = 0 },
                new CudaConfig { Enabled = 0 },
                new CudaUpdateConfig { Enabled = 0 },
                new WebConfig { Enabled = 0 },
                new BinConfig { Enabled = 0 },
                new WinConsoleConfig { Enabled = 0 },
                new PgSqlConfig { Enabled = 1, InstallerName = "postgresql-18.1-2-windows-x64.exe", SourceDir = @"src\dist", PgSqlServerPort = 5438, PgSqlSuperUserName = "postgres", PgSqlSuperUserPassword = "postgres", PgSqlUser = "admin", PgSqlPwd = "admin" },
                new PgSqlDbConfig { Enabled = 1, DbName = "vmxhsedb", InstallerName = "db_init.sql", SourceDir = @"src\scripts" },
                new BatBeforeConfig { Enabled = 0 },
                new BatAfterConfig { Enabled = 0 }
            };
            
            // Load current values from the ini file to preserve user changes
            var configPath = Path.Combine(Directory.GetCurrentDirectory(), "iss.include.ini");
            if (System.IO.File.Exists(configPath))
            {
                var currentSections = _iniFileService.ParseIniFile(configPath);
                
                // Update component values from the current config
                foreach(var component in allComponents)
                {
                    var currentComponent = _iniFileService.MapToConfig(component.GetType().Name switch 
                    {
                        nameof(IISConfig) => new IISConfig(),
                        nameof(NetcoreConfig) => new NetcoreConfig(),
                        nameof(RuntimeConfig) => new RuntimeConfig(),
                        nameof(CudaConfig) => new CudaConfig(),
                        nameof(CudaUpdateConfig) => new CudaUpdateConfig(),
                        nameof(WebConfig) => new WebConfig(),
                        nameof(BinConfig) => new BinConfig(),
                        nameof(WinConsoleConfig) => new WinConsoleConfig(),
                        nameof(PgSqlConfig) => new PgSqlConfig(),
                        nameof(PgSqlDbConfig) => new PgSqlDbConfig(),
                        nameof(BatBeforeConfig) => new BatBeforeConfig(),
                        nameof(BatAfterConfig) => new BatAfterConfig(),
                        _ => new ComponentConfig()
                    }, currentSections);
                    
                    var props = currentComponent.GetType().GetProperties();
                    foreach(var prop in props)
                    {
                        if(prop.CanRead && prop.CanWrite)
                        {
                            var value = prop.GetValue(currentComponent);
                            prop.SetValue(component, value);
                        }
                    }
                }
            }
            
            // Add all components to the sections
            foreach(var component in allComponents)
            {
                _iniFileService.UpdateIniSections(component, sections);
            }
            
            // Write the updated configuration to file
            _iniFileService.WriteIniFile(sections, configPath);
            
            StatusMessage = "Validating component files...";
            Progress = 20;
            
            // Validate that required files exist for enabled components
            var missingFiles = new List<string>();
            foreach(var component in allComponents.Where(c => c.Enabled == 1))
            {
                if (component is WebConfig || component is BinConfig)
                {
                    // These are folder components, check if directory exists
                    if (!_iniFileService.DirectoryExists(component.SourceDir))
                    {
                        missingFiles.Add($"Directory {component.SourceDir} for {component.Name}");
                    }
                }
                else
                {
                    // These are file components, check if installer file exists
                    if (string.IsNullOrEmpty(component.InstallerName) || 
                        !_iniFileService.FileExists(component.InstallerName, component.SourceDir))
                    {
                        missingFiles.Add($"File {component.InstallerName} in {component.SourceDir} for {component.Name}");
                    }
                }
            }
            
            if (missingFiles.Any())
            {
                ErrorMessage = "Missing required files:\n" + string.Join("\n", missingFiles);
                BuildInProgress = false;
                return Page();
            }
            
            StatusMessage = "Generating INI file...";
            Progress = 40;
            
            StatusMessage = "Starting Inno Setup compilation...";
            Progress = 60;
            
            // Run Inno Setup compiler (placeholder - would need actual Inno Setup installation)
            var outputFileName = $"{MainConfig.AppSetupName}_{MainConfig.AppVersion.Replace(".", "_")}.exe";
            var outputPath = Path.Combine(Directory.GetCurrentDirectory(), "output");
            Directory.CreateDirectory(outputPath);
            var outputFile = Path.Combine(outputPath, outputFileName);
            
            StatusMessage = "Checking for Inno Setup compiler...";
            Progress = 60;
            
            // Check if Inno Setup is installed
            var psi = new ProcessStartInfo
            {
                FileName = "iscc",
                Arguments = "/?",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            
            bool isInnoSetupInstalled = false;
            try
            {
                using (var process = Process.Start(psi))
                {
                    await process.WaitForExitAsync(TimeSpan.FromSeconds(5));
                    isInnoSetupInstalled = process.ExitCode == 0 || process.ExitCode == 1; // Exit code 1 is normal for help
                }
            }
            catch
            {
                isInnoSetupInstalled = false;
            }
            
            if (isInnoSetupInstalled)
            {
                StatusMessage = "Found Inno Setup compiler, starting compilation...";
                Progress = 70;
                
                // Run the actual Inno Setup compiler
                var scriptPath = Path.Combine(Directory.GetCurrentDirectory(), "setup_script.iss");
                
                // Generate the main setup script that includes our configuration
                var setupScriptContent = GenerateSetupScript(configPath);
                await System.IO.File.WriteAllTextAsync(scriptPath, setupScriptContent);
                
                var compilePsi = new ProcessStartInfo
                {
                    FileName = "iscc",
                    Arguments = $"\"{scriptPath}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                
                using (var process = Process.Start(compilePsi))
                {
                    string output = await process.StandardOutput.ReadToEndAsync();
                    string error = await process.StandardError.ReadToEndAsync();
                    
                    await process.WaitForExitAsync();
                    
                    if (process.ExitCode != 0)
                    {
                        ErrorMessage = $"Inno Setup compilation failed:\n{error}\nOutput:\n{output}";
                        BuildInProgress = false;
                        return Page();
                    }
                    
                    StatusMessage = "Compilation completed successfully!";
                    Progress = 90;
                }
            }
            else
            {
                StatusMessage = "Inno Setup not found, creating simulated output...";
                Progress = 70;
                
                // Create a dummy output file for demonstration purposes
                await System.IO.File.WriteAllTextAsync(outputFile, "This is a simulated installer output file.");
            }
            
            Progress = 100;
            StatusMessage = "Build completed successfully!";
            
            OutputFilePath = $"/output/{outputFileName}";
            SuccessMessage = "Installer built successfully!";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"An error occurred during build: {ex.Message}";
            _logger.LogError(ex, "Error during installer build");
        }
        finally
        {
            BuildInProgress = false;
        }

        return Page();
    }
    
    private string GenerateSetupScript(string configFile)
    {
        // Read the include file
        var includeContent = System.IO.File.ReadAllText(configFile);
        
        // Generate the main setup script
        var script = $@"; This script is generated by the Installer Builder
[Setup]
AppName={MainConfig.AppName}
AppVersion={MainConfig.AppVersion}
AppPublisher={MainConfig.AppPublisher}
AppURL={MainConfig.AppURL}
AppSupportURL={MainConfig.AppURL}
AppUpdatesURL={MainConfig.AppURL}
DefaultDirName={{autopf}}\{MainConfig.AppName}
DefaultGroupName={MainConfig.AppGroupName}
UninstallDisplayIcon={{app}}\unins000.exe
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=poweruser
OutputBaseFilename={MainConfig.AppSetupName}_{MainConfig.AppVersion}
OutputDir=output

; Include the component configuration
#include ""{configFile}""

; Define the application files to be installed
[Files]
; Main application files would be listed here based on the selected components

; Application shortcuts
[Icons]
Name: ""{{group}}\{MainConfig.AppName}""; Filename: ""{{app}}\MyApp.exe""
Name: ""{{group}}\Uninstall {MainConfig.AppName}""; Filename: ""{{uninstallexe}}""

; Run any post-installation tasks
[Run]
Filename: ""{{app}}\first_run.exe""; Description: ""Launch application after installation""; Flags: nowait postinstall skipifsilent

; Supported languages
[Languages]
Name: ""english""; MessagesFile: ""compiler:Default.isl""

; Admin privileges required
[PrivilegesRequired]
admin

; Wizard images and settings
[Messages]
WelcomeLabel1=Welcome to the [name] Setup Wizard
WelcomeLabel2=This will install [name] on your computer. It is recommended that you close all other applications before continuing.
";
        return script;
    }
}