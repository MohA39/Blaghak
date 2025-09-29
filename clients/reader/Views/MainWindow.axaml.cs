using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Templates;
using Avalonia.Threading;
using Avalonia.VisualTree;
using reader.API;
using reader.API.Types;
using reader.KeyManager;
using reader.ViewModels;
using System;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace reader.Views
{
    public partial class MainWindow : Window
    {
        const string keyFile = "key.dat";
        public MainWindow()
        {
            InitializeComponent();

            // Get the cryptographic key
            IKeyManager signing = new WindowsKeyManager();
            ECDsa key = signing.GetOrCreateKey("blaghak");

            if (!File.Exists(keyFile)) // User isn't registered
            {
                UserKeyData keyData = Requests.Register(signing.GetOrCreateKey("blaghak"));
                File.WriteAllText(keyFile, keyData.UserID + Environment.NewLine + keyData.KeyID);
                API.Helpers.RequestSigner.Init(key, keyData.KeyID, keyData.UserID);
            }
            else 
            {
                // Read registration from file
                string[] lines = File.ReadAllLines(keyFile);
                
                API.Helpers.RequestSigner.Init(key, lines[1], lines[0]);
            }


            // Always scroll to latest comment
            DataContextChanged += (_, _) =>
            {
                if (DataContext is MainWindowViewModel vm)
                {
                    vm.ScrollToEndRequested += () =>
                    {
                        Dispatcher.UIThread.Post(() =>
                        {
                            if (vm.SelectedReport.Comments.Count > 0)
                                CommentsListBox.ScrollIntoView(vm.SelectedReport.Comments[^1]);
                        });
                    };
                }
            };
        }


        private void DataGrid_DoubleTapped(object? sender, Avalonia.Input.TappedEventArgs e)
        {

            var source = e.Source as Border;
            var datagrid = sender as DataGrid;
            if (source is null || datagrid is null) return;
            if (source.Name == "CellBorder") // Item pressed
            {
                if (DataContext is MainWindowViewModel vm)
                {
                    var grid = (DataGrid)sender!;
                    var item = grid.SelectedItem; 
                    if (item is not null && vm.CellDoubleTappedCommand.CanExecute(item))
                        vm.CellDoubleTappedCommand.Execute(item);
                }
            }
            
        }

        private void TextBlock_Tapped_1(object? sender, Avalonia.Input.TappedEventArgs e)
        {
            // Attachment opened
            var fe = e.Source as TextBlock;
            var attachment = (Attachment)fe.DataContext;

            if (DataContext is MainWindowViewModel vm)
            {
                
                File.WriteAllBytes(attachment.Filename, Convert.FromBase64String(attachment.Content_B64));

                Process.Start("explorer", "\"" + Environment.CurrentDirectory + "\\" + attachment.Filename + "\"");
            }
        }
    }
}