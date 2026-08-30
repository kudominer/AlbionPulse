with open('AlbionDataAvalonia/Views/DashboardView.axaml', 'r', encoding='utf-8') as f:
    dview = f.read()

# Update get ingame text
dview = dview.replace('Content="You\'re good to go. Get ingame."', 'Content="{DynamicResource Dashboard_WaitingGame}"')
dview = dview.replace('Content="Data Upload Queue"', 'Content="Hàng đợi dữ liệu"')
dview = dview.replace('Content="Running Upload Task"', 'Content="Tác vụ đang chạy"')
dview = dview.replace('Content="Server"\n\t\t\t\t\tFontWeight="Bold"', 'Content="{DynamicResource Common_Server}"\n\t\t\t\t\tFontWeight="Bold"')
dview = dview.replace('Content="Player Name"\n\t\t\t\t\tFontWeight="Bold"', 'Content="{DynamicResource Common_Player}"\n\t\t\t\t\tFontWeight="Bold"')
dview = dview.replace('Content="Location"\n\t\t\t\t\tFontWeight="Bold"', 'Content="{DynamicResource Common_Location}"\n\t\t\t\t\tFontWeight="Bold"')

with open('AlbionDataAvalonia/Views/DashboardView.axaml', 'w', encoding='utf-8') as f:
    f.write(dview)

print("DashboardView.axaml updated with localization")
