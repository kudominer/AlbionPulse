# 1. Update MainViewModel with GameStatusBrush
with open('AlbionDataAvalonia/ViewModels/MainViewModel.cs', 'r', encoding='utf-8') as f:
    mvm = f.read()

game_props = '''    public IBrush GameStatusBrush => IsGameRunning ? Brush.Parse("#10B981") : Brush.Parse("#71717A");
    public string GameRunningStatusText => IsGameRunning ? "Albion Online đang chạy" : "Albion Online chưa mở";'''

mvm = mvm.replace('    public string GameRunningStatusText => IsGameRunning ? "Albion Online đang chạy" : "Albion Online chưa mở";', game_props)

mvm = mvm.replace(
    'OnPropertyChanged(nameof(GameRunningStatusText));',
    'OnPropertyChanged(nameof(GameRunningStatusText));\n                    OnPropertyChanged(nameof(GameStatusBrush));'
)

with open('AlbionDataAvalonia/ViewModels/MainViewModel.cs', 'w', encoding='utf-8') as f:
    f.write(mvm)
print("Updated MainViewModel with GameStatusBrush")

# 2. Patch DashboardView.axaml
with open('AlbionDataAvalonia/Views/DashboardView.axaml', 'r', encoding='utf-8') as f:
    dview = f.read()

hero_card = '''			<!-- GAMING LAUNCHER HERO CARD -->
			<Border Grid.Row="0" Margin="0,0,0,16" 
					Background="{DynamicResource AFMCardBackground}"
					BorderBrush="{DynamicResource AFMAccentGold}"
					BorderThickness="1"
					CornerRadius="10"
					Padding="16,12">
				<Grid ColumnDefinitions="*,Auto">
					<StackPanel VerticalAlignment="Center">
						<StackPanel Orientation="Horizontal" Spacing="8">
							<Ellipse Width="10" Height="10" 
									 Fill="{Binding GameStatusBrush}" 
									 VerticalAlignment="Center" />
							<TextBlock Text="{Binding GameRunningStatusText}" 
									   FontWeight="Bold" FontSize="14" VerticalAlignment="Center" />
						</StackPanel>
						<TextBlock Text="{Binding LauncherMessage}" 
								   IsVisible="{Binding HasLauncherMessage}"
								   FontSize="11" Foreground="{DynamicResource AFMAccentGold}" Margin="18,4,0,0" />
					</StackPanel>

					<StackPanel Grid.Column="1" Orientation="Horizontal" Spacing="8">
						<Button Command="{Binding CreateDesktopShortcutCommand}"
								Padding="10,8" CornerRadius="6"
								ToolTip.Tip="{DynamicResource Launcher_CreateShortcut}">
							<TextBlock Text="🖥️ Tạo Shortcut" VerticalAlignment="Center" />
						</Button>
						<Button Command="{Binding LaunchGameCommand}"
								Background="{DynamicResource AFMAccentGold}"
								Foreground="#18181B"
								FontWeight="Bold"
								Padding="16,8" CornerRadius="6"
								Cursor="Hand"
								IsEnabled="{Binding !IsGameRunning}">
							<StackPanel Orientation="Horizontal" Spacing="6">
								<TextBlock Text="🚀" VerticalAlignment="Center" />
								<TextBlock Text="{DynamicResource Launcher_PlayGame}" VerticalAlignment="Center" />
							</StackPanel>
						</Button>
					</StackPanel>
				</Grid>
			</Border>
'''

if 'GAMING LAUNCHER HERO CARD' not in dview:
    target = '<Grid\n\t\t\tMargin="10,10,10,10"\n\t\t\tColumnDefinitions="*"\n\t\t\tRowDefinitions="Auto, Auto, Auto, Auto, Auto">'
    dview = dview.replace(
        '<Grid\n\t\t\tMargin="10,10,10,10"\n\t\t\tColumnDefinitions="*"\n\t\t\tRowDefinitions="Auto, Auto, Auto, Auto, Auto">',
        '<Grid\n\t\t\tMargin="10,10,10,10"\n\t\t\tColumnDefinitions="*"\n\t\t\tRowDefinitions="Auto, Auto, Auto, Auto, Auto, Auto">\n' + hero_card
    )
    # Adjust row numbers of subsequent sections
    dview = dview.replace('<!--  QUEUE LINE  -->\n\t\t\t<Grid\n\t\t\t\tMargin="0,10,0,20"', '<!--  QUEUE LINE  -->\n\t\t\t<Grid Grid.Row="1"\n\t\t\t\tMargin="0,10,0,20"')
    dview = dview.replace('Grid.Row="1"\n\t\t\t\tMargin="0,10,0,10"\n\t\t\t\tColumnDefinitions="*"\n\t\t\t\tIsVisible="{Binding ShowEncrypted}"', 'Grid.Row="2"\n\t\t\t\tMargin="0,10,0,10"\n\t\t\t\tColumnDefinitions="*"\n\t\t\t\tIsVisible="{Binding ShowEncrypted}"')
    dview = dview.replace('Grid.Row="2"\n\t\t\t\tMargin="0,10,0,10"\n\t\t\t\tColumnDefinitions="*, *, *"\n\t\t\t\tIsVisible="{Binding ShowDataUi}"', 'Grid.Row="3"\n\t\t\t\tMargin="0,10,0,10"\n\t\t\t\tColumnDefinitions="*, *, *"\n\t\t\t\tIsVisible="{Binding ShowDataUi}"')
    dview = dview.replace('Grid.Row="2"\n\t\t\t\tMargin="0,10,0,10"\n\t\t\t\tColumnDefinitions="*"\n\t\t\t\tIsVisible="{Binding ShowChangeCity}"', 'Grid.Row="4"\n\t\t\t\tMargin="0,10,0,10"\n\t\t\t\tColumnDefinitions="*"\n\t\t\t\tIsVisible="{Binding ShowChangeCity}"')
    dview = dview.replace('Grid.Row="2"\n\t\t\t\tMargin="0,10,0,10"\n\t\t\t\tColumnDefinitions="*"\n\t\t\t\tIsVisible="{Binding ShowGetInGame}"', 'Grid.Row="5"\n\t\t\t\tMargin="0,10,0,10"\n\t\t\t\tColumnDefinitions="*"\n\t\t\t\tIsVisible="{Binding ShowGetInGame}"')
    
    with open('AlbionDataAvalonia/Views/DashboardView.axaml', 'w', encoding='utf-8') as f:
        f.write(dview)
    print("DashboardView.axaml updated with Gaming Launcher Hero Card")
else:
    print("DashboardView.axaml already has Hero Card")

# 3. Patch SettingsViewModel.cs
with open('AlbionDataAvalonia/ViewModels/SettingsViewModel.cs', 'r', encoding='utf-8') as f:
    svm = f.read()

if '_gameLauncherService' not in svm:
    svm = svm.replace(
        'private readonly DatabaseBackupService? databaseBackupService;',
        'private readonly DatabaseBackupService? databaseBackupService;\n    private readonly AlbionDataAvalonia.Launcher.GameLauncherService? _gameLauncherService;'
    )
    svm = svm.replace(
        'DatabaseBackupService? databaseBackupService = null)',
        'DatabaseBackupService? databaseBackupService = null, AlbionDataAvalonia.Launcher.GameLauncherService? gameLauncherService = null)'
    )
    svm = svm.replace(
        'this.databaseBackupService = databaseBackupService;',
        'this.databaseBackupService = databaseBackupService;\n        this._gameLauncherService = gameLauncherService;'
    )

    settings_launcher_props = '''
    [ObservableProperty]
    private string launcherSettingsStatus = string.Empty;

    [RelayCommand]
    private void AutoDetectGamePath()
    {
        if (_gameLauncherService != null)
        {
            var detected = _gameLauncherService.DetectGameExecutablePath();
            if (!string.IsNullOrWhiteSpace(detected))
            {
                UserSettings.GameExecutablePath = detected;
                LauncherSettingsStatus = $"Đã tìm thấy: {detected}";
            }
            else
            {
                LauncherSettingsStatus = "Không tìm thấy game tự động. Hãy nhập đường dẫn thủ công.";
            }
        }
    }

    [RelayCommand]
    private void CreateDesktopShortcutFromSettings()
    {
        if (_gameLauncherService != null)
        {
            _gameLauncherService.CreateDesktopShortcut(out var msg);
            LauncherSettingsStatus = msg;
        }
    }
'''
    svm = svm.replace('    public bool IsVietnamese', settings_launcher_props + '\n    public bool IsVietnamese')

    with open('AlbionDataAvalonia/ViewModels/SettingsViewModel.cs', 'w', encoding='utf-8') as f:
        f.write(svm)
    print("SettingsViewModel.cs updated with launcher commands")
else:
    print("SettingsViewModel.cs already patched")

# 4. Patch SettingsView.axaml
with open('AlbionDataAvalonia/Views/SettingsView.axaml', 'r', encoding='utf-8') as f:
    sview = f.read()

launcher_settings_ui = '''                    <!-- Game Launcher Settings -->
                    <Border Background="{DynamicResource AFMCardBackground}" BorderBrush="{DynamicResource AFMCardBorder}" BorderThickness="1" CornerRadius="8" Padding="14,10" Margin="0,0,0,12">
                        <StackPanel Spacing="8">
                            <TextBlock Text="Cấu hình Khởi chạy Albion Online (Smart Launcher)" FontWeight="Bold" FontSize="14" Foreground="{DynamicResource AFMAccentGold}" />
                            <TextBlock Text="{DynamicResource Launcher_GamePath}" FontSize="12" Foreground="{DynamicResource AFMTextSecondary}" />
                            <Grid ColumnDefinitions="*,Auto" Margin="0,2,0,4">
                                <TextBox Text="{Binding UserSettings.GameExecutablePath}" Watermark="Ví dụ: C:\\Program Files\\AlbionOnline\\game\\Albion-Online.exe" />
                                <Button Grid.Column="1" Command="{Binding AutoDetectGamePathCommand}" Content="{DynamicResource Launcher_AutoDetect}" Margin="8,0,0,0" Padding="10,6" />
                            </Grid>
                            <WrapPanel Orientation="Horizontal" Margin="0,4,0,0">
                                <CheckBox Content="{DynamicResource Launcher_AutoConnectSetting}" IsChecked="{Binding UserSettings.AutoConnectOnGameStart}" Margin="0,0,24,0" />
                                <Button Command="{Binding CreateDesktopShortcutFromSettingsCommand}" Content="{DynamicResource Launcher_CreateShortcut}" Padding="10,6" />
                            </WrapPanel>
                            <TextBlock Text="{Binding LauncherSettingsStatus}" FontSize="11" Foreground="{DynamicResource AFMAccentGold}" Margin="0,2,0,0" />
                        </StackPanel>
                    </Border>
'''

if 'Cấu hình Khởi chạy Albion Online' not in sview:
    target = '<!-- Language Settings -->'
    sview = sview.replace(target, launcher_settings_ui + '\n                    ' + target)
    with open('AlbionDataAvalonia/Views/SettingsView.axaml', 'w', encoding='utf-8') as f:
        f.write(sview)
    print("SettingsView.axaml updated with Game Launcher settings card")
else:
    print("SettingsView.axaml already has launcher card")
