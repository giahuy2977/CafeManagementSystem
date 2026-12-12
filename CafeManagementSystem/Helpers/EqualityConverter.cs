using System;
using System.Globalization;
using System.Windows.Data;

namespace CafeManagementSystem.Helpers
{
    /// <summary>
    /// MultiValueConverter so sánh bằng 2 giá trị (dùng để đánh dấu thẻ bàn đang chọn trên SalesView).
    /// </summary>
    public class EqualityConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 2)
            {
                return false;
            }

            if (values[0] == null || values[1] == null)
            {
                return false;
            }

            return Equals(values[0], values[1]);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
