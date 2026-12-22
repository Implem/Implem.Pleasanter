using Implem.DefinitionAccessor;
using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.DataTypes;
using Implem.Pleasanter.Libraries.General;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Security;
using Implem.Pleasanter.Libraries.Settings;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using MailProvider = Implem.ParameterAccessor.Parts.MailProvider;
namespace Implem.Pleasanter.Models
{
    public static class OutgoingMailValidators
    {
        /// <summary>
        /// Fixed:
        /// </summary>
        public static Error.Types OnEditing(Context context, SiteSettings ss)
        {
            if (!context.CanSendMail(ss: ss))
            {
                return Error.Types.HasNotPermission;
            }
            return Error.Types.None;
        }

        /// <summary>
        /// Fixed:
        /// </summary>
        public static ErrorData OnSending(
            Context context, SiteSettings ss, OutgoingMailModel outgoingMailModel)
        {
            if (!context.CanSendMail(ss: ss))
            {
                return new ErrorData(type: Error.Types.HasNotPermission);
            }
            if (!OutgoingMailUtilities.ManagementTargetExists(
                context: context,
                outgoingMailModel: outgoingMailModel))
            {
                return new ErrorData(type: Error.Types.NotFound);
            }
            if (Parameters.Mail.Provider == MailProvider.SendGrid
                && string.IsNullOrWhiteSpace(outgoingMailModel.To)
                && string.IsNullOrWhiteSpace(Parameters.Mail.FixedFrom)
                && string.IsNullOrWhiteSpace(Parameters.Mail.SupportFrom))
            {
                return new ErrorData(type: Error.Types.RequireMailAddresses);
            }
            if (string.IsNullOrWhiteSpace(outgoingMailModel.To)
                && string.IsNullOrWhiteSpace(outgoingMailModel.Cc)
                && string.IsNullOrWhiteSpace(outgoingMailModel.Bcc))
            {
                return new ErrorData(type: Error.Types.RequireMailAddresses);
            }
            var badTo = MailAddressValidators.BadMailAddress(
                addresses: outgoingMailModel.To);
            if (badTo.Type != Error.Types.None) return badTo;
            var badCc = MailAddressValidators.BadMailAddress(
                addresses: outgoingMailModel.Cc);
            if (badCc.Type != Error.Types.None) return badCc;
            var badBcc = MailAddressValidators.BadMailAddress(
                addresses: outgoingMailModel.Bcc);
            if (badBcc.Type != Error.Types.None) return badBcc;
            var externalTo = MailAddressValidators.ExternalMailAddress(
                addresses: outgoingMailModel.To);
            if (externalTo.Type != Error.Types.None) return externalTo;
            var externalCc = MailAddressValidators.ExternalMailAddress(
                addresses: outgoingMailModel.Cc);
            if (externalCc.Type != Error.Types.None) return externalCc;
            var externalBcc = MailAddressValidators.ExternalMailAddress(
                addresses: outgoingMailModel.Bcc);
            if (externalBcc.Type != Error.Types.None) return externalBcc;
            return new ErrorData(type: Error.Types.None);
        }
    }
}
