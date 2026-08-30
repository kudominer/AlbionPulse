with open('AlbionDataAvalonia/ViewModels/SettingsViewModel.cs', 'r', encoding='utf-8') as f:
    content = f.read()

target = '''        AFMUploader afmUploader,
        DatabaseBackupService databaseBackupService)'''

replacement = '''        AFMUploader afmUploader,
        DatabaseBackupService databaseBackupService,
        AlbionDataAvalonia.Launcher.GameLauncherService? gameLauncherService = null)'''

content = content.replace(target, replacement)

with open('AlbionDataAvalonia/ViewModels/SettingsViewModel.cs', 'w', encoding='utf-8') as f:
    f.write(content)

print("Fixed SettingsViewModel constructor parameter list")
