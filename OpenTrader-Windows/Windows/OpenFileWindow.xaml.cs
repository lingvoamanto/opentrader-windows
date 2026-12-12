using OpenTrader.Item;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace OpenTrader.Windows
{
    /// <summary>
    /// Interaction logic for OpenFileWindow.xaml
    /// </summary>
    public partial class OpenFileWindow : Window
    {
        public SaveDelegate OnSave;
        public OpenFileWindow()
        {
            InitializeComponent();
            Populate();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private List<Data.ScriptFile> allScripts = new List<Data.ScriptFile>();

        void Populate()
        {
            allScripts = Data.ScriptFile.GetAll().OrderBy(s => s.Name).ToList();
            ApplyFilter();
        }

        void ApplyFilter()
        {
            var text = SearchText.Text?.Trim() ?? "";
            ScriptList.Items.Clear();

            foreach (var scriptFile in allScripts)
            {
                if (text.Length > 0 &&
                    (scriptFile.Name ?? "").IndexOf(text, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                ScriptList.Items.Add(new ScriptItem() { ScriptFile = scriptFile });
            }
        }

        private void SearchText_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter();
        }

        private void OpenSelected()
        {
            if (ScriptList.SelectedItem is not ScriptItem selected)
                return;

            var callback = OnSave;
            Close();
            callback?.Invoke(selected);
        }

        private void OpenButton_Click(object sender, RoutedEventArgs e)
        {
            OpenSelected();
        }

        private void ScriptList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            // only when an item was double-clicked, not the empty area
            if (ItemsControl.ContainerFromElement(ScriptList, e.OriginalSource as DependencyObject) is ListBoxItem)
                OpenSelected();
        }

        private void RenameButton_Click(object sender, RoutedEventArgs e)
        {
            if (ScriptList.SelectedItem is not ScriptItem selected)
                return;

            var scriptFile = selected.ScriptFile;
            var newName = PromptForName(scriptFile.Name);
            if (newName == null || newName == scriptFile.Name)
                return;

            if (newName.Length == 0)
            {
                MessageBox.Show(this, "Please enter a name for the strategy.", "Rename",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var nameTaken = allScripts.Any(s =>
                s.Guid != scriptFile.Guid &&
                string.Equals(s.Name, newName, StringComparison.OrdinalIgnoreCase));

            if (nameTaken)
            {
                MessageBox.Show(this, $"There is already a strategy called \"{newName}\". Please choose a different name.",
                                "Rename", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            scriptFile.Name = newName;
            scriptFile.Modified = DateTime.Now;
            scriptFile.Save();

            allScripts = allScripts.OrderBy(s => s.Name).ToList();
            ApplyFilter();

            foreach (ScriptItem item in ScriptList.Items)
            {
                if (item.ScriptFile.Guid == scriptFile.Guid)
                {
                    ScriptList.SelectedItem = item;
                    break;
                }
            }
        }

        private string? PromptForName(string? currentName)
        {
            var textBox = new TextBox { Text = currentName ?? "", Margin = new Thickness(10, 10, 10, 5) };
            var okButton = new Button { Content = "OK", IsDefault = true, Width = 75, Margin = new Thickness(5) };
            var cancelButton = new Button { Content = "Cancel", IsCancel = true, Width = 75, Margin = new Thickness(5) };

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(5)
            };
            buttons.Children.Add(okButton);
            buttons.Children.Add(cancelButton);

            var panel = new StackPanel();
            panel.Children.Add(textBox);
            panel.Children.Add(buttons);

            var dialog = new Window
            {
                Title = "Rename",
                Content = panel,
                Width = 350,
                SizeToContent = SizeToContent.Height,
                Owner = this,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize,
                ShowInTaskbar = false
            };

            okButton.Click += (s, args) => dialog.DialogResult = true;
            dialog.Loaded += (s, args) => { textBox.Focus(); textBox.SelectAll(); };

            return dialog.ShowDialog() == true ? textBox.Text.Trim() : null;
        }
    }
}
