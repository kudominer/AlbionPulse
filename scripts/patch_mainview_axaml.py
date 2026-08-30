with open('AlbionDataAvalonia/Views/MainView.axaml', 'r', encoding='utf-8') as f:
    view = f.read()

# Update branding header
old_header = '''					<Label HorizontalAlignment="Center" VerticalAlignment="Center" FontWeight="Bold"
						Content="Albion Free Market" Padding="0 15 0 0" />
					<Label HorizontalAlignment="Center" VerticalAlignment="Center" FontWeight="DemiBold"
						Content="Data Client" Padding="0 5 0 15" />'''

new_header = '''					<Label HorizontalAlignment="Center" VerticalAlignment="Center" FontWeight="Bold" FontSize="18"
						Foreground="{DynamicResource AFMAccentGold}" Content="AlbionPulse" Padding="0 15 0 0" />
					<Label HorizontalAlignment="Center" VerticalAlignment="Center" FontWeight="Normal" FontSize="11"
						Foreground="{DynamicResource AFMTextSecondary}" Content="Passive Market Assistant" Padding="0 2 0 15" />'''

view = view.replace(old_header, new_header)

# Localize Main button
view = view.replace('<TextBlock Text="Main" VerticalAlignment="Center" />', '<TextBlock Text="{DynamicResource Nav_Dashboard}" VerticalAlignment="Center" />')
view = view.replace('<TextBlock Text="Combat" VerticalAlignment="Center" />', '<TextBlock Text="{DynamicResource Nav_Combat}" VerticalAlignment="Center" />')
view = view.replace('<TextBlock Text="Gathering" VerticalAlignment="Center" />', '<TextBlock Text="{DynamicResource Nav_Gathering}" VerticalAlignment="Center" />')
view = view.replace('<TextBlock Text="Loot" VerticalAlignment="Center" />', '<TextBlock Text="{DynamicResource Nav_Loot}" VerticalAlignment="Center" />')
view = view.replace('<TextBlock Text="Awakened" VerticalAlignment="Center" />', '<TextBlock Text="{DynamicResource Nav_Legendary}" VerticalAlignment="Center" />')
view = view.replace('<TextBlock Text="Trades" VerticalAlignment="Center" />', '<TextBlock Text="{DynamicResource Nav_Trades}" VerticalAlignment="Center" />')
view = view.replace('<TextBlock Text="Mails" VerticalAlignment="Center" />', '<TextBlock Text="{DynamicResource Nav_Mails}" VerticalAlignment="Center" />')
view = view.replace('<TextBlock Text="Settings" VerticalAlignment="Center" />', '<TextBlock Text="{DynamicResource Nav_Settings}" VerticalAlignment="Center" />')
view = view.replace('<TextBlock Text="Logs" VerticalAlignment="Center" />', '<TextBlock Text="{DynamicResource Nav_Logs}" VerticalAlignment="Center" />')

# Insert Flip Market button after Trades button
flip_btn = '''
					<!-- Flip Market Button with Icon -->
					<Button Classes="menu" Margin="10" HorizontalAlignment="Stretch"
						Classes.active="{Binding IsFlipProfitSelected}"
						Command="{Binding ShowFlipProfitCommand}">
						<StackPanel Orientation="Horizontal">
							<PathIcon
								Data="M16,6L18.29,8.29L13.41,13.17L9.41,9.17L2,16.59L3.41,18L9.41,12L13.41,16L19.71,9.71L22,12V6H16Z"
								Width="16" Height="16" Margin="0,0,8,0" />
							<TextBlock Text="{DynamicResource Nav_FlipProfit}" VerticalAlignment="Center" />
						</StackPanel>
					</Button>
'''

if 'IsFlipProfitSelected' not in view:
    trades_marker = '</Button>\n\n\t\t\t\t\t<!-- Mails Button with Icon -->'
    view = view.replace(trades_marker, '</Button>\n' + flip_btn + '\n\t\t\t\t\t<!-- Mails Button with Icon -->')

with open('AlbionDataAvalonia/Views/MainView.axaml', 'w', encoding='utf-8') as f:
    f.write(view)

print("MainView.axaml updated successfully")
