using System;
using System.Windows;
using System.Windows.Data;
using NetworkPacketSniffer.ViewModels;

namespace NetworkPacketSniffer
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
        }
    }

    public class BoolToStatusConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            if (value is bool boolValue)
                return boolValue ? "🔴 ЗАХВАТ АКТИВЕН" : "🟢 ГОТОВ";
            return "🟢 ГОТОВ";
        }

        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}