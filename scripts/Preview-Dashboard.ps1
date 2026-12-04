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
$controller = [HydroFlow.Controller.SCADAController]::new($simulation.Bus)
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
Save-View 'dashboard'
$tabs.SelectedIndex = 1
Save-View 'controls'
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
if ($timer.IsEnabled) { throw 'Dashboard timer did not stop on close.' }
$app.Shutdown()
Write-Host 'WPF screens rendered, tab count checked and polling/shutdown smoke checks passed.'
