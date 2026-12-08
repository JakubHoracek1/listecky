using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Listecky.Converters;

/// <summary>Najde štětec papíru pro danou barvu lístečku (zdroj "Note.{barva}").</summary>
public sealed class NoteColorToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        Application.Current.FindResource($"Note.{value}");

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}