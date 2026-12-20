using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Teklif_Sepeti.Infrastructure
{
    /// <summary>
    /// Uygulama tr-TR kültüründe çalışıyor; tr-TR'de '.' binlik ayıracı olduğu için
    /// &lt;input type="number"&gt;'ın gönderdiği "12.50" değeri 1250 olarak okunurdu.
    /// Bu binder ondalık sayıları hem "12.50" hem "12,50" biçiminde doğru okur.
    /// </summary>
    public class InvariantDecimalModelBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var valueResult = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);
            if (valueResult == ValueProviderResult.None)
            {
                return Task.CompletedTask;
            }

            bindingContext.ModelState.SetModelValue(bindingContext.ModelName, valueResult);
            var raw = valueResult.FirstValue?.Trim();

            if (string.IsNullOrEmpty(raw))
            {
                if (bindingContext.ModelMetadata.IsReferenceOrNullableType)
                {
                    bindingContext.Result = ModelBindingResult.Success(null);
                }
                return Task.CompletedTask;
            }

            if (TryParse(raw, out var value))
            {
                bindingContext.Result = ModelBindingResult.Success(value);
            }
            else
            {
                bindingContext.ModelState.TryAddModelError(
                    bindingContext.ModelName,
                    $"'{raw}' geçerli bir sayı değil.");
            }

            return Task.CompletedTask;
        }

        public static bool TryParse(string raw, out decimal value)
        {
            // "1.234,56" (tr) -> "1234.56"; "12,5" -> "12.5"; "12.5" olduğu gibi kalır
            var normalized = raw.Replace(" ", "");
            if (normalized.Contains(',') && normalized.Contains('.'))
            {
                normalized = normalized.LastIndexOf(',') > normalized.LastIndexOf('.')
                    ? normalized.Replace(".", "").Replace(',', '.')
                    : normalized.Replace(",", "");
            }
            else
            {
                normalized = normalized.Replace(',', '.');
            }

            return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
        }
    }

    public class InvariantDecimalModelBinderProvider : IModelBinderProvider
    {
        public IModelBinder? GetBinder(ModelBinderProviderContext context)
        {
            var type = Nullable.GetUnderlyingType(context.Metadata.ModelType) ?? context.Metadata.ModelType;
            return type == typeof(decimal) ? new InvariantDecimalModelBinder() : null;
        }
    }
}
