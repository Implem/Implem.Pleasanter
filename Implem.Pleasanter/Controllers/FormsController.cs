using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.DataTypes;
using Implem.Pleasanter.Libraries.General;
using Implem.Pleasanter.Libraries.Html;
using Implem.Pleasanter.Libraries.HtmlParts;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Responses;
using Implem.Pleasanter.Libraries.Search;
using Implem.Pleasanter.Libraries.Server;
using Implem.Pleasanter.Libraries.Settings;
using Implem.Pleasanter.Libraries.Web;
using Implem.Pleasanter.Models;
using Implem.PleasanterFilters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using Microsoft.AspNetCore.Antiforgery;
using System.Web.Helpers;
using System.Text.Json;
using System.Threading.Tasks;
using Implem.DefinitionAccessor;
using System.Reflection;
using Implem.Pleasanter.Libraries.Security.Captcha;
namespace Implem.Pleasanter.Controllers
{
    [AllowAnonymous]
    [FormsAttributes]
    [ConditionalValidateAntiForgeryToken]
    public class FormsController : Controller
    {
        private const string FormCreateSuccess = "FormCreateSuccess";
        private readonly IAntiforgery _antiforgery;
        private readonly ICaptchaVerificationService _captchaVerificationService;

        public FormsController(IAntiforgery antiforgery, ICaptchaVerificationService captchaVerificationService)
        {
            _antiforgery = antiforgery;
            _captchaVerificationService = captchaVerificationService;
        }

        [AcceptVerbs(HttpVerbs.Get, HttpVerbs.Post)]
        public ActionResult New(string guid)
        {
            var context = new Context();
            var id = context.Id; // context.IsFormの場合には new Context()中で SiteId を取得する
            var log = new SysLogModel(context: context);
            var model = new ItemModel(context: context, referenceId: id);
            var siteModel = model.GetSite(context: context);
            var ss = siteModel.SiteSettings;
            if (context.Ajax && HtmlGuides.IsDisplayControl(context: context))
            {
                if (!IsFormAvailable(context, ss))
                {
                    return Content(InvalidRequestJson(context, log));
                }
                model.SetSite(
                    context: context,
                    siteOnly: true,
                    initSiteSettings: true);
                var json = HtmlGuides.GuideJson(
                    context: context,
                    ss: model.Site.SiteSettings);
                log.Finish(context: context, responseSize: json.Length);
                return Content(json);
            }
            if (!IsFormAvailable(context, ss))
            {
                var htmlUnavailable = model.FormUnavailable(context: context);
                ViewBag.HtmlBody = htmlUnavailable;
                log.Finish(context: context, responseSize: htmlUnavailable.Length);
                return context.RedirectData.Url.IsNullOrEmpty()
                    ? View()
                        : (ActionResult)Redirect(context.RedirectData.Url);
            }
            if (!siteModel.WithinFormLimits(context: context))
            {
                var htmlOverLimit = model.FormOverLimit(context: context);
                ViewBag.HtmlBody = htmlOverLimit;
                log.Finish(context: context, responseSize: htmlOverLimit.Length, message: "Form registration limit reached.");
                return context.RedirectData.Url.IsNullOrEmpty()
                    ? View()
                        : (ActionResult)Redirect(context.RedirectData.Url);
            }

            context.Tokens = _antiforgery.GetAndStoreTokens(HttpContext);

            var html = model.New(context: context);
            ViewBag.HtmlBody = html;
            log.Finish(context: context, responseSize: html.Length);
            return context.RedirectData.Url.IsNullOrEmpty()
                ? View()
                    : (ActionResult)Redirect(context.RedirectData.Url);
        }

        private static bool IsCurrentDateInPeriod(Context context, DateTime? localStartDateTime, DateTime? localEndDateTime)
        {
            var currentDateTime = DateTime.Now;

            if (localStartDateTime.HasValue && currentDateTime <= localStartDateTime.Value)
            {
                return false;
            }

            if (localEndDateTime.HasValue && currentDateTime > localEndDateTime.Value)
            {
                return false;
            }

            return true;
        }

        [HttpPost]
        public ActionResult SearchDropDown(string guid)
        {
            var context = new Context();
            var id = context.Id; // context.IsFormの場合には new Context()中で SiteId を取得する
            var model = new ItemModel(context: context, referenceId: id);
            var ss = model.GetSite(context: context).SiteSettings;
            var log = new SysLogModel(context: context);
            if (!IsFormAvailable(context, ss))
            {
                return Content(InvalidRequestJson(context, log));
            }
            var json = model.SearchDropDown(context: context);
            log.Finish(context: context, responseSize: json.Length);
            return Content(json);
        }

        [HttpPost]
        public ActionResult SelectSearchDropDown(string guid)
        {
            var context = new Context();
            var id = context.Id; // context.IsFormの場合には new Context()中で SiteId を取得する
            var model = new ItemModel(context: context, referenceId: id);
            var ss = model.GetSite(context: context).SiteSettings;
            var log = new SysLogModel(context: context);
            if (!IsFormAvailable(context, ss))
            {
                return Content(InvalidRequestJson(context, log));
            }
            var json = model.SelectSearchDropDown(context: context);
            log.Finish(context: context, responseSize: json.Length);
            return Content(json);
        }

        [HttpPost]
        [EnableRateLimiting("PublicForm")]
        public async Task<string> Create(string guid)
        {
            var context = new Context();
            var id = context.Id; // context.IsFormの場合には new Context()中で SiteId を取得する
            var log = new SysLogModel(context: context);
            var model = new ItemModel(context: context, referenceId: id);
            var siteModel = model.GetSite(context: context);
            var ss = siteModel.SiteSettings;
            if (!IsFormAvailable(context, ss))
            {
                return InvalidRequestJson(context, log);
            }
            var captchaResult = await _captchaVerificationService.VerifyAsync(context);
            if (!captchaResult.Success)
            {
                var errorJson = captchaResult.ErrorType.MessageJson(context: context);
                var errorCodes = string.Join(",", captchaResult.ErrorCodes);
                log.Finish(context: context, responseSize: errorJson.Length, message: $"CAPTCHA verification failed: {errorCodes}");
                return errorJson;
            }
            if (!siteModel.WithinFormLimits(context: context))
            {
                var overLimitJson = Error.Types.OverLimitForm.MessageJson(context: context);
                log.Finish(context: context, responseSize: overLimitJson.Length, message: "Form registration limit reached.");
                return overLimitJson;
            }
            var json = model.Create(context: context);
            var urlOfThanks = Locations.FormThanks(
                context: context,
                controller: context.Controller,
                guid: context.Guid);
            var isSuccess = IsFormCreateSuccess(
                json: json,
                urlOfThanks: urlOfThanks);
            if (isSuccess)
            {
                TempData[FormCreateSuccess] = true;
                siteModel.AddFormCount(context: context);
            }
            log.Finish(context: context, responseSize: json.Length);
            return json;
        }

        [AcceptVerbs(HttpVerbs.Get, HttpVerbs.Post)]
        public ActionResult Thanks(string guid)
        {
            if (TempData[FormCreateSuccess] is not true)
            {
                return RedirectToRoute("Binaries", new { controller = "forms", action = "new", guid = guid });
            }
            var context = new Context();
            var id = int.TryParse(guid, out int parsed) ? parsed : context.Id;
            var log = new SysLogModel(context: context);
            var model = new ItemModel(context: context, referenceId: id);
            var html = model.FormThanks(context: context);
            ViewBag.HtmlBody = html;
            log.Finish(context: context, responseSize: html.Length);
            return context.RedirectData.Url.IsNullOrEmpty()
                ? View()
                    : (ActionResult)Redirect(context.RedirectData.Url);
        }

        [NonAction]
        private static bool IsFormAvailable(Context context, SiteSettings ss)
        {
            return IsCurrentDateInPeriod(
                context,
                ss.FormStartDateTime?.ToLocal(context),
                ss.FormEndDateTime?.ToLocal(context));
        }

        [NonAction]
        private static string InvalidRequestJson(Context context, SysLogModel log)
        {
            var error = Error.Types.InvalidRequest.MessageJson(context: context);
            log.Finish(context: context, responseSize: error.Length);
            return error;
        }

        [NonAction]
        internal static bool IsFormCreateSuccess(string json, string urlOfThanks)
        {
            return json
                .Deserialize<List<Response>>()
                ?.Any(response => response.Method == "Href"
                    && response.Value?.ToString() == urlOfThanks) == true;
        }

    }
}