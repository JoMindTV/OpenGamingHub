using System;
using System.Windows;
using System.Windows.Controls;

namespace OpenGamingHub.Views;

public partial class ProfileEditorView : UserControl
{
    public event Action? BackRequested;

    public ProfileEditorView()
    {
        InitializeComponent();
    }

    private void BackButton_Click(
        object sender,
        RoutedEventArgs e)
    {
        BackRequested?.Invoke();
    }
}