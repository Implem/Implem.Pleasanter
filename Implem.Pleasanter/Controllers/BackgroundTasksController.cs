using Implem.DefinitionAccessor;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Search;
using Implem.Pleasanter.Libraries.Security;
using Implem.Pleasanter.Models;
using Implem.PleasanterTools;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
namespace Implem.Pleasanter.Controllers
{
    [Authorize]
    public class BackgroundTasksController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public string Do()
        {
            var context = new Context();
            if (Parameters.BackgroundTask.Enabled)
            {
                var fromLoopback = FromLoopback(
                    context: context,
                    fromLoopbackHost: out var fromLoopbackHost);
                if (fromLoopback == false)
                {
                    return Forbidden(
                        context: context,
                        fromLoopbackHost: fromLoopbackHost);
                }
                var backgroundTasks = new BackgroundTasks(context: context);
                if (context.QueryStrings.Bool("NoLog"))
                {
                    return backgroundTasks.Do();
                }
                else
                {
                    var log = new SysLogModel(context: context);
                    var html = backgroundTasks.Do();
                    log.Finish(context: context, responseSize: html.Length);
                    return html;
                }
            }
            else
            {
                return null;
            }
        }

        [AllowAnonymous]
        [HttpGet]
        public string DeleteLog()
        {
            var context = new Context();
            if (Parameters.BackgroundTask.Enabled)
            {
                var fromLoopback = FromLoopback(
                    context: context,
                    fromLoopbackHost: out var fromLoopbackHost);
                if (fromLoopback == false)
                {
                    return Forbidden(
                        context: context,
                        fromLoopbackHost: fromLoopbackHost);
                }
                var backgroundTasks = new BackgroundTasks(context: context);
                if (context.QueryStrings.Bool("NoLog"))
                {
                    return backgroundTasks.DeleteLog();
                }
                else
                {
                    var log = new SysLogModel(context: context);
                    var html = backgroundTasks.DeleteLog();
                    log.Finish(context: context, responseSize: html.Length);
                    return html;
                }
            }
            else
            {
                return null;
            }
        }

        [AllowAnonymous]
        [HttpGet]
        public string RebuildSearchIndexes()
        {
            var context = new Context();
            if (Parameters.BackgroundTask.Enabled)
            {
                var fromLoopback = FromLoopback(
                    context: context,
                    fromLoopbackHost: out var fromLoopbackHost);
                if (fromLoopback == false)
                {
                    return Forbidden(
                        context: context,
                        fromLoopbackHost: fromLoopbackHost);
                }
                if (context.QueryStrings.Bool("NoLog"))
                {
                    Indexes.RebuildSearchIndexes(context: context);
                }
                else
                {
                    var log = new SysLogModel(context: context);
                    Indexes.RebuildSearchIndexes(
                        context: context,
                        siteId: context.QueryStrings.Long("SiteId"));
                    log.Finish(context: context, responseSize: 0);
                }
            }
            return null;
        }

        private bool FromLoopback(Context context, out bool fromLoopbackHost)
        {
            var originalFor = Request.Headers[
                Microsoft.AspNetCore.HttpOverrides.ForwardedHeadersDefaults
                    .XOriginalForHeaderName];
            fromLoopbackHost = IpAddresses.IsLoopback(ipAddress: context.UserHostName);
            return fromLoopbackHost
                && (originalFor.Count == 0
                    || IpAddresses.IsLoopback(ipAddress: originalFor.ToString()));
        }

        private string Forbidden(Context context, bool fromLoopbackHost)
        {
            var log = new SysLogModel(context: context);
            context.SysLogsStatus = StatusCodes.Status403Forbidden;
            log.Finish(
                context: context,
                responseSize: 0,
                message: fromLoopbackHost
                    ? "BackgroundTasks was rejected because X-Original-For is not loopback."
                    : "BackgroundTasks was rejected because the request source is not loopback.");
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return string.Empty;
        }
    }
}