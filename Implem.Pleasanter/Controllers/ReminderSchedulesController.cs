using Implem.DefinitionAccessor;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Security;
using Implem.Pleasanter.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
namespace Implem.Pleasanter.Controllers
{
    [Authorize]
    public class ReminderSchedulesController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public string Remind()
        {
            var context = new Context();
            if (Parameters.Reminder.Enabled && !Parameters.BackgroundService.Reminder)
            {
                var originalFor = Request.Headers[
                    Microsoft.AspNetCore.HttpOverrides.ForwardedHeadersDefaults
                        .XOriginalForHeaderName];
                var fromLoopbackHost = IpAddresses.IsLoopback(ipAddress: context.UserHostName);
                var fromLoopback = fromLoopbackHost
                    && (originalFor.Count == 0
                        || IpAddresses.IsLoopback(ipAddress: originalFor.ToString()));
                if (fromLoopback == false)
                {
                    var log = new SysLogModel(context: context);
                    context.SysLogsStatus = StatusCodes.Status403Forbidden;
                    log.Finish(
                        context: context,
                        responseSize: 0,
                        message: fromLoopbackHost
                            ? "Remind was rejected because X-Original-For is not loopback."
                            : "Remind was rejected because the request source is not loopback.");
                    Response.StatusCode = StatusCodes.Status403Forbidden;
                    return string.Empty;
                }
                if (context.QueryStrings.Bool("NoLog"))
                {
                    return ReminderScheduleUtilities.Remind(context: context);
                }
                else
                {
                    var log = new SysLogModel(context: context);
                    var json = ReminderScheduleUtilities.Remind(context: context);
                    log.Finish(context: context, responseSize: json.Length);
                    return json;
                }
            }
            else
            {
                return null;
            }
        }
    }
}