using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
namespace Implem.PleasanterFilters
{
    public class CheckRouteArgumentsAttributes : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (filterContext.ActionDescriptor is ControllerActionDescriptor actionDescriptor
                && IsApiController(actionDescriptor: actionDescriptor) == false
                && actionDescriptor.Parameters
                    .Where(static parameter => IsTarget(name: parameter.Name))
                    .Any(parameter => IsMismatched(
                        filterContext: filterContext,
                        parameter: parameter)))
            {
                Reject(filterContext: filterContext);
            }
        }

        private static bool IsApiController(ControllerActionDescriptor actionDescriptor)
        {
            var controllerType = actionDescriptor.ControllerTypeInfo;
            return controllerType
                .GetCustomAttributes(inherit: true)
                .OfType<IApiBehaviorMetadata>()
                .Any()
                    || controllerType.Assembly
                        .GetCustomAttributes()
                        .OfType<IApiBehaviorMetadata>()
                        .Any();
        }

        private static bool IsTarget(string name)
        {
            return string.Equals(
                name,
                "id",
                StringComparison.OrdinalIgnoreCase)
                    || string.Equals(
                        name,
                        "reference",
                        StringComparison.OrdinalIgnoreCase)
                    || string.Equals(
                        name,
                        "guid",
                        StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsMismatched(
            ActionExecutingContext filterContext,
            ParameterDescriptor parameter)
        {
            if (HasBindingError(
                filterContext: filterContext,
                name: parameter.Name))
            {
                return true;
            }
            var argument = filterContext.ActionArguments.TryGetValue(
                parameter.Name,
                out var value)
                    ? value
                    : DefaultValue(type: parameter.ParameterType);
            var routeValue = RouteValue(
                filterContext: filterContext,
                name: parameter.Name);
            return routeValue == null
                ? HasValue(argument: argument)
                : Differs(
                    argument: argument,
                    routeValue: routeValue);
        }

        private static bool HasBindingError(ActionExecutingContext filterContext, string name)
        {
            return filterContext.ModelState
                .Where(o => string.Equals(
                    o.Key,
                    name,
                    StringComparison.OrdinalIgnoreCase))
                .Any(static o => o.Value.Errors.Count > 0);
        }

        private static object DefaultValue(Type type)
        {
            return type.IsValueType
                ? Activator.CreateInstance(type)
                : null;
        }

        private static string RouteValue(ActionExecutingContext filterContext, string name)
        {
            var routeValue = filterContext.RouteData.Values.TryGetValue(
                name,
                out var value)
                    ? Convert.ToString(
                        value,
                        CultureInfo.InvariantCulture)
                    : null;
            return string.IsNullOrEmpty(routeValue)
                ? null
                : routeValue;
        }

        private static bool HasValue(object argument)
        {
            return argument switch
            {
                null => false,
                string text => text != string.Empty,
                long or int => Convert.ToInt64(
                    argument,
                    CultureInfo.InvariantCulture) != 0,
                _ => true
            };
        }

        private static bool Differs(object argument, string routeValue)
        {
            return argument switch
            {
                long or int => long.TryParse(
                    routeValue,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var number) == false
                        || number != Convert.ToInt64(
                            argument,
                            CultureInfo.InvariantCulture),
                _ => string.Equals(
                    Convert.ToString(
                        argument,
                        CultureInfo.InvariantCulture),
                    routeValue,
                    StringComparison.OrdinalIgnoreCase) == false
            };
        }

        private static void Reject(ActionExecutingContext filterContext)
        {
            var statusCodePagesFeature = filterContext.HttpContext.Features
                .Get<IStatusCodePagesFeature>();
            if (statusCodePagesFeature != null)
            {
                statusCodePagesFeature.Enabled = false;
            }
            filterContext.Result = new BadRequestResult();
        }
    }
}