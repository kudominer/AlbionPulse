# Patch SettingsViewModel.cs
with open('AlbionDataAvalonia/ViewModels/SettingsViewModel.cs', 'r', encoding='utf-8') as f:
    svm = f.read()

language_props = '''    public bool IsVietnamese
    {
        get => UserSettings.Language == "vi-VN";
        set
        {
            if (value && UserSettings.Language != "vi-VN")
            {
                UserSettings.Language = "vi-VN";
                AlbionDataAvalonia.Localization.LocalizationService.SetLanguage("vi-VN");
                OnPropertyChanged(nameof(IsVietnamese));
                OnPropertyChanged(nameof(IsEnglish));
            }
        }
    }

    public bool IsEnglish
    {
        get => UserSettings.Language == "en-US";
        set
        {
            if (value && UserSettings.Language != "en-US")
            {
                UserSettings.Language = "en-US";
                AlbionDataAvalonia.Localization.LocalizationService.SetLanguage("en-US");
                OnPropertyChanged(nameof(IsVietnamese));
                OnPropertyChanged(nameof(IsEnglish));
            }
        }
    }
'''

if 'public bool IsVietnamese' not in svm:
    svm = svm.replace(
        '    [ObservableProperty]\n    private UserSettings userSettings;',
        '    [ObservableProperty]\n    private UserSettings userSettings;\n\n' + language_props
    )
    with open('AlbionDataAvalonia/ViewModels/SettingsViewModel.cs', 'w', encoding='utf-8') as f:
        f.write(svm)
    print("SettingsViewModel.cs patched with language properties")
else:
    print("SettingsViewModel.cs already has language properties")

# Patch SettingsView.axaml
with open('AlbionDataAvalonia/Views/SettingsView.axaml', 'r', encoding='utf-8') as f:
    sview = f.read()

lang_ui = '''                    <!-- Language Settings -->
                    <Border Background="{DynamicResource AFMCardBackground}" BorderBrush="{DynamicResource AFMCardBorder}" BorderThickness="1" CornerRadius="8" Padding="14,10" Margin="0,0,0,12">
                        <StackPanel Spacing="6">
                            <TextBlock Text="{DynamicResource Settings_Language}" FontWeight="Bold" FontSize="14" Foreground="{DynamicResource AFMAccentGold}" />
                            <TextBlock Text="{DynamicResource Settings_LanguageDesc}" FontSize="12" Foreground="{DynamicResource AFMTextSecondary}" />
                            <StackPanel Orientation="Horizontal" Spacing="24" Margin="0,8,0,0">
                                <RadioButton Content="{DynamicResource Settings_Vietnamese}" IsChecked="{Binding IsVietnamese}" />
                                <RadioButton Content="{DynamicResource Settings_English}" IsChecked="{Binding IsEnglish}" />
                            </StackPanel>
                        </StackPanel>
                    </Border>

                    <!-- Flip Market Settings -->
                    <Border Background="{DynamicResource AFMCardBackground}" BorderBrush="{DynamicResource AFMCardBorder}" BorderThickness="1" CornerRadius="8" Padding="14,10" Margin="0,0,0,12">
                        <StackPanel Spacing="6">
                            <TextBlock Text="Flip Market" FontWeight="Bold" FontSize="14" Foreground="{DynamicResource AFMAccentGold}" />
                            <CheckBox Content="{DynamicResource Settings_CrossCityDefault}" IsChecked="{Binding UserSettings.FlipCrossCity}" />
                            <TextBlock Text="{DynamicResource Settings_CrossCityDefaultDesc}" FontSize="11" Foreground="{DynamicResource AFMTextSecondary}" Margin="28,-4,0,0" />
                        </StackPanel>
                    </Border>
'''

if 'Settings_Language' not in sview:
    target = '<StackPanel Spacing="16" Margin="0,14,0,0">'
    sview = sview.replace(target, target + '\n' + lang_ui)
    with open('AlbionDataAvalonia/Views/SettingsView.axaml', 'w', encoding='utf-8') as f:
        f.write(sview)
    print("SettingsView.axaml patched with language and flip settings")
else:
    print("SettingsView.axaml already patched")

# Patch MainWindow.axaml title and overlay
with open('AlbionDataAvalonia/Views/MainWindow.axaml', 'r', encoding='utf-8') as f:
    mwin = f.read()

mwin = mwin.replace('Title="Albion Data Client"', 'Title="AlbionPulse"')
mwin = mwin.replace('Background="#F2303030"', 'Background="#F218181B"')
mwin = mwin.replace('Text="Starting Albion Data Clientâ€¦"', 'Text="Khởi động AlbionPulse..."')
with open('AlbionDataAvalonia/Views/MainWindow.axaml', 'w', encoding='utf-8') as f:
    f.write(mwin)
print("MainWindow.axaml updated")
