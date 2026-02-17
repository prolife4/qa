using System.Text;

public class IniFileService
{
    public Dictionary<string, Dictionary<string, string>> ParseIniFile(string filePath)
    {
        var sections = new Dictionary<string, Dictionary<string, string>>();
        var currentSection = new Dictionary<string, string>();
        string? currentSectionName = null;

        foreach (var line in File.ReadAllLines(filePath))
        {
            var trimmedLine = line.Trim();

            if (trimmedLine.StartsWith("[") && trimmedLine.EndsWith("]"))
            {
                if (currentSectionName != null)
                {
                    sections[currentSectionName] = currentSection;
                }

                currentSectionName = trimmedLine.Substring(1, trimmedLine.Length - 2);
                currentSection = new Dictionary<string, string>();
            }
            else if (trimmedLine.Contains("=") && currentSectionName != null)
            {
                var parts = trimmedLine.Split(new[] { '=' }, 2);
                var key = parts[0].Trim();
                var value = parts[1].Trim();
                
                // Remove quotes if present
                if (value.StartsWith("\"") && value.EndsWith("\""))
                    value = value.Substring(1, value.Length - 2);
                    
                currentSection[key] = value;
            }
        }

        if (currentSectionName != null)
        {
            sections[currentSectionName] = currentSection;
        }

        return sections;
    }

    public void WriteIniFile(Dictionary<string, Dictionary<string, string>> sections, string filePath)
    {
        var sb = new StringBuilder();

        foreach (var section in sections)
        {
            sb.AppendLine($"[{section.Key}]");
            foreach (var kvp in section.Value)
            {
                sb.AppendLine($"{kvp.Key}={kvp.Value}");
            }
            sb.AppendLine();
        }

        File.WriteAllText(filePath, sb.ToString());
    }

    public T MapToConfig<T>(Dictionary<string, Dictionary<string, string>> sections) where T : ConfigSection, new()
    {
        var config = new T();
        var configType = typeof(T);
        
        if (sections.ContainsKey(config.Name))
        {
            var section = sections[config.Name];
            
            foreach (var property in configType.GetProperties())
            {
                if (property.Name == "Name") continue; // Skip the Name property
                
                var key = GetIniKeyName(property.Name);
                if (section.ContainsKey(key))
                {
                    var value = section[key];
                    
                    if (property.PropertyType == typeof(int))
                    {
                        property.SetValue(config, int.Parse(value));
                    }
                    else if (property.PropertyType == typeof(string))
                    {
                        property.SetValue(config, value);
                    }
                }
            }
        }

        return config;
    }

    public void UpdateIniSections<T>(T config, Dictionary<string, Dictionary<string, string>> sections) where T : ConfigSection
    {
        var configType = typeof(T);
        var section = new Dictionary<string, string>();

        foreach (var property in configType.GetProperties())
        {
            if (property.Name == "Name") continue; // Skip the Name property
            
            var value = property.GetValue(config);
            if (value != null)
            {
                var key = GetIniKeyName(property.Name);
                
                if (property.PropertyType == typeof(bool))
                {
                    section[key] = ((bool)value) ? "1" : "0";
                }
                else if (property.PropertyType == typeof(int))
                {
                    section[key] = value.ToString()!;
                }
                else
                {
                    section[key] = value.ToString()!;
                }
            }
        }

        sections[config.Name] = section;
    }

    private static string GetIniKeyName(string propertyName)
    {
        // Convert PascalCase to the expected INI format
        // Example: SetupIconFile -> SetupIconFile, AppName -> AppName
        return propertyName;
    }
}