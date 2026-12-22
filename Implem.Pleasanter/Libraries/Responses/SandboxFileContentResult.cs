using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using System.Threading.Tasks;
namespace Implem.Pleasanter.Libraries.Responses
{
    public class SandboxFileContentResult : FileContentResult
    {
        public const string ContentSecurityPolicy = "sandbox";
        public SandboxFileContentResult(byte[] fileContents, string contentType)
            : base(fileContents, contentType)
        {
        }

        public override Task ExecuteResultAsync(ActionContext context)
        {
            context.HttpContext.Response.Headers.Append(
                HeaderNames.ContentSecurityPolicy,
                ContentSecurityPolicy);
            return base.ExecuteResultAsync(context);
        }
    }
}
