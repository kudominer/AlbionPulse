with open('AlbionDataAvalonia/App.axaml.cs', 'r', encoding='utf-8') as f:
    content = f.read()

target = 'await settings.InitializeSettings();'
replacement = '''await settings.InitializeSettings();
        AlbionDataAvalonia.Localization.LocalizationService.Initialize(settings.UserSettings.Language);'''

if 'LocalizationService.Initialize' not in content:
    content = content.replace(target, replacement, 1)
    with open('AlbionDataAvalonia/App.axaml.cs', 'w', encoding='utf-8') as f:
        f.write(content)
    print("Updated App.axaml.cs with LocalizationService.Initialize")
else:
    print("Already updated App.axaml.cs")
