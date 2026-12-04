/*
 * File: ModulePanel.xaml.cs
 * Author: Jacob Fonseca
 * Project: HydroFlow SCADA
 * Task: HF-85
 *
 * Presents existing dashboard rows without adding a bus subscription or timer.
 */
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using HydroFlow.Controller.Dashboard;

namespace HydroFlow.UI;

public partial class ModulePanel : UserControl
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title), typeof(string), typeof(ModulePanel), new PropertyMetadata(""));
    public static readonly DependencyProperty SymbolProperty = DependencyProperty.Register(
        nameof(Symbol), typeof(string), typeof(ModulePanel), new PropertyMetadata(""));
    public static readonly DependencyProperty RowsProperty = DependencyProperty.Register(
        nameof(Rows), typeof(IEnumerable<DashboardRow>), typeof(ModulePanel), new PropertyMetadata(null));

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Symbol { get => (string)GetValue(SymbolProperty); set => SetValue(SymbolProperty, value); }
    public IEnumerable<DashboardRow>? Rows { get => (IEnumerable<DashboardRow>?)GetValue(RowsProperty); set => SetValue(RowsProperty, value); }

    public ModulePanel() => InitializeComponent();
}
