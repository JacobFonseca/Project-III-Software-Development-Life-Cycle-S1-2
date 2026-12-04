# HF-85: render the combined Sprint 3 screens for review on the Windows runner.
# This is a repeatable smoke check, not a classroom usability test.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
$folder = Join-Path $PSScriptRoot '../Hydroflow/HydroFlow.UI/bin/Release/net8.0-windows'
$folder = (Resolve-Path $folder).Path
Get-ChildItem $folder -Filter '*.dll' | ForEach-Object {
    try { [void][System.Reflection.Assembly]::LoadFrom($_.FullName) } catch [System.BadImageFormatException] { }
}
$app = [System.Windows.Application]::new()
$theme = [System.Windows.ResourceDictionary]::new()
$theme.set_Source([System.Uri]::new('pack://application:,,,/HydroFlow.UI;component/Theme.xaml'))
$app.Resources.MergedDictionaries.Add($theme)
$app.ShutdownMode = [System.Windows.ShutdownMode]::OnExplicitShutdown
$source = [System.Func[string, HydroFlow.Core.IDataSource]] {
    param($name)
    return [HydroFlow.Core.LoopingFileReader]::new((Join-Path $folder "data/$name"))
}
$simulation = [HydroFlow.Devices.Simulation]::new($source)
$native = Join-Path $folder 'runtimes/win-x64/native/e_sqlite3.dll'
if (Test-Path $native) { [void][System.Runtime.InteropServices.NativeLibrary]::Load($native) }
$logger = [HydroFlow.Logging.SqliteTelemetryLogger]::new((Join-Path $folder 'preview.db'))
$logger.Attach($simulation.Bus)
$controller = [HydroFlow.Controller.SCADAController]::new($simulation.Bus)
$invoker = [HydroFlow.Core.CommandInvoker]::new($simulation.Bus)
$fan = $simulation.Actuators | Where-Object DeviceId -eq 'FAN-01'
$valve = $simulation.Actuators | Where-Object DeviceId -eq 'VLV-01'
$climate = [HydroFlow.Controller.ClimateAutomation]::new($simulation.Bus, $invoker, $fan)
$refill = [HydroFlow.Controller.RefillAutomation]::new($simulation.Bus, $invoker, $valve)
$commands = [System.Collections.Generic.List[HydroFlow.Core.TelemetryPacket]]::new()
$simulation.Bus.Subscribe([System.Action[HydroFlow.Core.TelemetryPacket]] {
    param($packet)
    if ($packet.Type -eq 'Command') { $commands.Add($packet) }
})
Write-Host "Theme resources present: $($app.Resources.Contains('AccentBrush'))"
try { $window = [HydroFlow.UI.MainWindow]::new() }
catch {
    $failure = $_.Exception
    while ($null -ne $failure) {
        Write-Host $failure.ToString()
        $failure = $failure.InnerException
    }
    throw
}
$window.Logger = $logger
$window.Start($simulation, 0.5)
$window.Show()
for ($i = 0; $i -lt 12; $i++) { $simulation.Tick() }

function Flush-Layout {
    $window.UpdateLayout()
    $frame = [System.Windows.Threading.DispatcherFrame]::new()
    [void]$window.Dispatcher.BeginInvoke([System.Windows.Threading.DispatcherPriority]::Background, [System.Action] { $frame.Continue = $false })
    [System.Windows.Threading.Dispatcher]::PushFrame($frame)
    $window.UpdateLayout()
}
function Save-View([string]$name) {
    Flush-Layout
    $image = [System.Windows.Media.Imaging.RenderTargetBitmap]::new([int]$window.ActualWidth, [int]$window.ActualHeight, 96, 96, [System.Windows.Media.PixelFormats]::Pbgra32)
    $image.Render($window)
    $encoder = [System.Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($image))
    $stream = [System.IO.File]::Create((Join-Path $PSScriptRoot "../preview/$name.png"))
    try { $encoder.Save($stream) } finally { $stream.Dispose() }
}
New-Item (Join-Path $PSScriptRoot '../preview') -ItemType Directory -Force | Out-Null
$tabs = $window.FindName('MainTabs')
if ($tabs.Items.Count -ne 3) { throw 'Expected Dashboard, Controls and Event history tabs.' }
if ($window.FindName('ReadingsGrid').Items.Count -ne 12) { throw 'Expected all 12 device rows.' }
$sensorCount = 0
foreach ($name in @('ClimatePanel', 'WaterPanel', 'NutrientsPanel', 'LightingPanel')) {
    $sensorCount += @($window.FindName($name).Rows).Count
}
if ($sensorCount -ne 7) { throw 'Expected seven live sensor rows across the module panels.' }
$originalControls = $window.FindName('OverviewControlsSlot').Content
$originalHistory = $window.FindName('OverviewHistorySlot').Content
$filter = $originalHistory.FindName('FilterComboBox')
$filter.SelectedIndex = 2
for ($cycle = 0; $cycle -lt 3; $cycle++) {
    $tabs.SelectedIndex = 1
    Flush-Layout
    if (-not [object]::ReferenceEquals($originalControls, $window.FindName('ControlPanelSlot').Content)) {
        throw 'Tab switch replaced the controls instance.'
    }
    $tabs.SelectedIndex = 2
    Flush-Layout
    if (-not [object]::ReferenceEquals($originalHistory, $window.FindName('HistoryTabSlot').Content)) {
        throw 'Tab switch replaced the history instance.'
    }
    $tabs.SelectedIndex = 0
    Flush-Layout
}
if ($filter.SelectedIndex -ne 2) { throw 'History filter was reset by tab switching.' }
$filter.SelectedIndex = 0
Save-View 'dashboard' 
$tabs.SelectedIndex = 1
Save-View 'controls'
$panel = $window.FindName('ControlPanelSlot').Content
$panel.FindName('LedIntensityInput').Text = '60'
$panel.FindName('LedColorChoice').SelectedIndex = 1
function Find-Button($element, [string]$label, [string]$deviceId = '') {
    if ($element -is [System.Windows.Controls.Button] -and $element.Content -eq $label) {
        if ($deviceId -eq '' -or $element.DataContext.DeviceId -eq $deviceId) { return $element }
    }
    for ($child = 0; $child -lt [System.Windows.Media.VisualTreeHelper]::GetChildrenCount($element); $child++) {
        $found = Find-Button ([System.Windows.Media.VisualTreeHelper]::GetChild($element, $child)) $label $deviceId
        if ($null -ne $found) { return $found }
    }
    return $null
}
$applyColor = Find-Button $panel 'Apply colour'
if ($null -eq $applyColor) { throw 'LED colour action not found.' }
$beforeCommands = $commands.Count
$applyColor.RaiseEvent([System.Windows.RoutedEventArgs]::new([System.Windows.Controls.Button]::ClickEvent))
$ledOn = Find-Button $panel 'ON' 'LED-01'
if ($null -eq $ledOn) { throw 'LED ON action not found.' }
$ledOn.RaiseEvent([System.Windows.RoutedEventArgs]::new([System.Windows.Controls.Button]::ClickEvent))
$light = $simulation.Actuators | Where-Object DeviceId -eq 'LED-01'
if (-not $light.IsOn -or $light.Setting -ne 60 -or $light.Color.ToString() -ne 'White') {
    throw 'LED controls did not apply White at 60 percent.'
}
if ($commands.Count -ne ($beforeCommands + 2)) { throw 'Expected one command per colour and ON action.' }
Save-View 'controls-led-on'
$tabs.SelectedIndex = 2
Save-View 'event-history-empty'
$tabs.SelectedIndex = 0
$window.Width = 900
$window.Height = 650
Save-View 'dashboard-small'
$timerField = $window.GetType().GetField('_timer', [System.Reflection.BindingFlags]'NonPublic,Instance')
$timer = $timerField.GetValue($window)
if ($timer.Interval.TotalSeconds -ne 0.5) { throw 'Dashboard ignored the polling setting.' }
$window.Close()
$logger.Dispose()
if ($timer.IsEnabled) { throw 'Dashboard timer did not stop on close.' }
$app.Shutdown()
Write-Host 'WPF screens rendered, tab count checked and polling/shutdown smoke checks passed.'
