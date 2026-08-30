with open('AlbionDataAvalonia/Settings/UserSettings.cs', 'r', encoding='utf-8') as f:
    content = f.read()

new_props = '''    private string language = "vi-VN";
    public string Language
    {
        get => language;
        set
        {
            if (language != value)
            {
                language = value;
                OnPropertyChanged(nameof(Language));
                Log.Information("Language set to {Language}", language);
            }
        }
    }

    private bool flipCrossCity = true;
    public bool FlipCrossCity
    {
        get => flipCrossCity;
        set
        {
            if (flipCrossCity != value)
            {
                flipCrossCity = value;
                OnPropertyChanged(nameof(FlipCrossCity));
                Log.Information("Flip cross city set to {FlipCrossCity}", flipCrossCity);
            }
        }
    }

    protected virtual void OnPropertyChanged'''

if 'public string Language' not in content:
    content = content.replace('    protected virtual void OnPropertyChanged', new_props)
    with open('AlbionDataAvalonia/Settings/UserSettings.cs', 'w', encoding='utf-8') as f:
        f.write(content)
    print("Updated UserSettings.cs successfully")
else:
    print("Already updated")
