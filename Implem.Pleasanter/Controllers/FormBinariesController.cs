using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Responses;
using Implem.Pleasanter.Libraries.Settings;
using Implem.Pleasanter.Models;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.RateLimiting;
using System.Collections.Generic;
using System.Linq;
namespace Implem.Pleasanter.Controllers
{
    [Authorize]
    [AllowAnonymous]
    [ConditionalValidateAntiForgeryToken]
    public class FormBinariesController : Controller
    {
        private readonly IAntiforgery _antiforgery;

        public FormBinariesController(IAntiforgery antiforgery)
        {
            _antiforgery = antiforgery;
        }

        [HttpGet]
        [ResponseCache(Duration = int.MaxValue)]
        public ActionResult SiteImageIcon(string reference)
        {
            var context = new Context();
            var id = context.Id;
            if (reference.ToLower() == "forms")
            {
                var (bytes, contentType) = BinaryUtilities.SiteImageIcon(
                    context: context,
                    siteModel: new SiteModel(context: context, siteId: id));
                return new FileContentResult(bytes, contentType);
            }
            else
            {
                return null;
            }
        }

        [HttpPost]
        [EnableRateLimiting("PublicForm")]
        public string UploadImage(string reference, string guid, ICollection<IFormFile> file)
        {
            var context = new Context(files: file);
            var id = context.Id;
            var log = new SysLogModel(context: context);
            var json = BinaryUtilities.UploadImage(
                context: context,
                id: id);
            log.Finish(context: context, responseSize: json.Length);
            return json;
        }

        [HttpDelete]
        [EnableRateLimiting("PublicForm")]
        public string DeleteImage(string reference, string guid)
        {
            var context = new Context();
            var log = new SysLogModel(context: context);
            var json = BinaryUtilities.DeleteImage(context: context, guid: guid);
            log.Finish(context: context, responseSize: json.Length);
            return json;
        }

        [HttpGet]
        public ActionResult Download(string reference, string guid)
        {
            var context = new Context();
            var log = new SysLogModel(context: context);
            var file = BinaryUtilities.Download(context: context, guid: guid);
            log.Finish(context: context, responseSize: file?.FileContents?.Length ?? 0);
            var result = FileContentResults.DownloadResult(file: file);
            if (result == null)
            {
                return RedirectToAction("notfound", "errors");
            }
            return result;
        }

        [HttpGet]
        public ActionResult DownloadTemp(string reference, string guid)
        {
            var context = new Context();
            var log = new SysLogModel(context: context);
            var file = BinaryUtilities.DownloadTemp(context: context, guid: guid);
            log.Finish(context: context, responseSize: file?.FileContents?.Length ?? 0);
            var result = FileContentResults.DownloadResult(file: file);
            if (result == null)
            {
                return RedirectToAction("notfound", "errors");
            }
            return result;
        }

        [HttpGet]
        public ActionResult Show(string reference, string guid)
        {
            var context = new Context();
            var log = new SysLogModel(context: context);
            var file = BinaryUtilities.Download(
                context: context,
                guid: guid,
                readMode: BinaryReadMode.BufferIfPreviewable);
            log.Finish(context: context, responseSize: FileContentResults.ResponseSize(file: file));
            if (file == null)
            {
                return RedirectToAction("notfound", "errors");
            }
            return FileContentResults.ShowResult(file: file);
        }

        [HttpGet]
        public ActionResult ShowTemp(string reference, string guid)
        {
            var context = new Context();
            var log = new SysLogModel(context: context);
            var file = BinaryUtilities.DownloadTemp(
                context: context,
                guid: guid);
            log.Finish(context: context, responseSize: FileContentResults.ResponseSize(file: file));
            return FileContentResults.ShowResult(file: file);
        }

        [HttpPost]
        [EnableRateLimiting("PublicForm")]
        public string DeleteTemp(string reference, string guidOfForm)
        {
            var context = new Context();
            var log = new SysLogModel(context: context);
            var json = BinaryUtilities.DeleteTemp(context: context);
            log.Finish(context: context, responseSize: json.Length);
            return json.ToString();
        }

        [HttpPost]
        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        [EnableRateLimiting("PublicForm")]
        public ActionResult Upload(string guidOfForm)
        {
            var files = Request.Form.Files;
            var context = new Context(files: files.ToList());
            var id = context.Id;
            var log = new SysLogModel(context: context);
            var contentRangeHeader = Request.Headers["Content-Range"].FirstOrDefault();
            var contentRange = BinaryUtilities.GetContentRange(contentRangeHeader: contentRangeHeader);
            var content = BinaryUtilities.UploadFile(context, id, contentRange);
            log.Finish(context: context, responseSize: content.Length);
            return new ContentResult()
            {
                Content = content,
                ContentType = "application/json",
            };
        }
    }
}