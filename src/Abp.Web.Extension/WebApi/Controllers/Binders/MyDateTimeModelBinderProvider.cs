using System;
using System.Threading.Tasks;
using Abp.Extensions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Abp.WebApi.Controllers.Binders;

public class MyDateTimeModelBinderProvider : IModelBinderProvider
{
    public IModelBinder GetBinder(ModelBinderProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Metadata.UnderlyingOrModelType == typeof(DateTime) ? new ConvertDateTimeModelBinder() : null;
    }
}

public class ConvertDateTimeModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        ArgumentNullException.ThrowIfNull(bindingContext);
        var name = bindingContext.ModelName;
        var input = bindingContext.ValueProvider.GetValue(name);
        if (input == ValueProviderResult.None)
        {
            return Task.CompletedTask;
        }

        bindingContext.ModelState.SetModelValue(name, input);
        var value = input.FirstValue;
        if (string.IsNullOrWhiteSpace(value) || value is "null" or "undefined")
        {
            if (bindingContext.ModelMetadata.IsReferenceOrNullableType)
            {
                bindingContext.Result = ModelBindingResult.Success(null);
            }
            else
            {
                var requiredMessage = bindingContext.ModelMetadata.ModelBindingMessageProvider.ValueMustNotBeNullAccessor;
                bindingContext.ModelState.TryAddModelError(name, requiredMessage(input.ToString()));
            }
        }
        else
        {
            var date = value.IsNumber()
                ? TimeZoneInfo.ConvertTime(DateTime.UnixEpoch.AddMilliseconds(value.ToLong()), TimeZoneInfo.Local)
                : DateTime.Parse(value, input.Culture);
            bindingContext.Result = ModelBindingResult.Success(date);
        }

        return Task.CompletedTask;
    }
}
