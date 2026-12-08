using Implem.DefinitionAccessor;
using Implem.Libraries.Utilities;
using Implem.Pleasanter.Interfaces;
using Implem.Pleasanter.Libraries.DataSources;
using Implem.Pleasanter.Libraries.DataTypes;
using Implem.Pleasanter.Libraries.Mails;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Responses;
using Implem.Pleasanter.Libraries.Server;
using Implem.Pleasanter.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
namespace Implem.Pleasanter.Libraries.Settings
{
    [Serializable()]
    public class Notification : ISettingListItem
    {
        private const string RelatedUsersPlaceholder = "[RelatedUsers]";

        public int Id { get; set; }
        public Types Type;
        public string Prefix;
        public string Subject;
        public string Address;
        public string CcAddress;
        public string BccAddress;
        public string Token;
        public MethodTypes? MethodType;
        public string Encoding;
        public string MediaType = "application/json";
        public string Headers;
        public bool? UseCustomFormat;
        public string Format;
        public string Body;
        public List<string> MonitorChangesColumns;
        public int BeforeCondition;
        public int AfterCondition;
        public Expressions Expression;
        public bool? AfterCreate;
        public bool? AfterUpdate;
        public bool? AfterDelete;
        public bool? AfterCopy;
        public bool? AfterBulkUpdate;
        public bool? AfterBulkDelete;
        public bool? AfterImport;
        public bool? Disabled;
        [NonSerialized]
        public int Index;
        public int? Delete;

        public enum Types : int
        {
            Mail = 1,
            Slack = 2,
            ChatWork = 3,
            Line = 4,
            LineGroup = 5,
            Teams = 6,
            RocketChat = 7,
            InCircle = 8,
            HttpClient = 9,
            LineWorks = 10,
        }

        public enum Expressions : int
        {
            Or = 1,
            And = 2
        }

        public enum MethodTypes : int
        {
            Get = 1,
            Post = 2,
            Put = 3,
            Delete = 4
        }

        public Notification()
        {
        }

        public Notification(Types type, List<string> monitorChangesColumns)
        {
            Type = type;
            MonitorChangesColumns = monitorChangesColumns;
        }

        public Notification(
            int id,
            Types type,
            string prefix,
            string subject,
            string address,
            string ccAddress,
            string bccAddress,
            string token,
            MethodTypes methodType,
            string encoding,
            string mediaType,
            string headers,
            bool? useCustomFormat,
            string format,
            List<string> monitorChangesColumns,
            int beforeCondition,
            int afterCondition,
            Expressions expression,
            bool afterCreate,
            bool afterUpdate,
            bool afterDelete,
            bool afterCopy,
            bool afterBulkUpdate,
            bool afterBulkDelete,
            bool afterImport,
            bool disabled)
        {
            Id = id;
            Type = type;
            Prefix = prefix;
            Subject = subject;
            Address = address;
            CcAddress = ccAddress;
            BccAddress = bccAddress;
            Token = token;
            MethodType = methodType;
            Encoding = encoding;
            MediaType = mediaType;
            Headers = headers;
            UseCustomFormat = useCustomFormat;
            Format = format;
            MonitorChangesColumns = monitorChangesColumns;
            BeforeCondition = beforeCondition;
            AfterCondition = afterCondition;
            Expression = expression;
            AfterCreate = afterCreate;
            AfterUpdate = afterUpdate;
            AfterDelete = afterDelete;
            AfterCopy = afterCopy;
            AfterBulkUpdate = afterBulkUpdate;
            AfterBulkDelete = afterBulkDelete;
            AfterImport = afterImport;
            Disabled = disabled;
        }

        [OnDeserialized]
        private void OnDeserialized(StreamingContext streamingContext)
        {
            MethodType = MethodType ?? MethodTypes.Get;
        }

        [OnSerializing]
        private void OnSerializing(StreamingContext streamingContext)
        {
        }

        public void Update(
            Types type,
            string prefix,
            string subject,
            string address,
            string ccAddress,
            string bccAddress,
            string token,
            MethodTypes methodType,
            string encoding,
            string mediaType,
            string headers,
            bool? useCustomFormat,
            string format,
            List<string> monitorChangesColumns,
            int beforeCondition,
            int afterCondition,
            Expressions expression,
            bool afterCreate,
            bool afterUpdate,
            bool afterDelete,
            bool afterCopy,
            bool afterBulkUpdate,
            bool afterBulkDelete,
            bool afterImport,
            bool disabled)
        {
            Type = type;
            Prefix = prefix;
            Subject = subject;
            Address = address;
            CcAddress = ccAddress;
            BccAddress = bccAddress;
            Token = token;
            MethodType = methodType;
            Encoding = encoding;
            MediaType = mediaType;
            Headers = headers;
            UseCustomFormat = useCustomFormat;
            Format = format;
            MonitorChangesColumns = monitorChangesColumns;
            BeforeCondition = beforeCondition;
            AfterCondition = afterCondition;
            Expression = expression;
            AfterCreate = afterCreate;
            AfterUpdate = afterUpdate;
            AfterDelete = afterDelete;
            AfterCopy = afterCopy;
            AfterBulkUpdate = afterBulkUpdate;
            AfterBulkDelete = afterBulkDelete;
            AfterImport = afterImport;
            Disabled = disabled;
        }

        public void Send(
            Context context,
            SiteSettings ss,
            string title,
            string body,
            Dictionary<Column, string> valuesTo = null,
            Dictionary<Column, string> valuesCc = null,
            Dictionary<Column, string> valuesBcc = null,
            bool create = false)
        {
            if (Disabled == true)
            {
                return;
            }
            var from = MailAddressUtilities.Get(
                context: context,
                userId: context.UserId,
                withFullName: true);
            switch (Type)
            {
                case Types.Mail:
                    if (Parameters.Notification.Mail)
                    {
                        var mailFrom = MimeKit.MailboxAddress.Parse(
                            Addresses.BadAddress(addresses: from) == string.Empty
                                ? from
                                : Parameters.Mail.SupportFrom);
                        var to = MailAddresses(
                            context: context,
                            addresses: Address,
                            values: valuesTo,
                            create: create);
                        var cc = MailAddresses(
                            context: context,
                            addresses: CcAddress,
                            values: valuesCc,
                            create: create);
                        var bcc = MailAddresses(
                            context: context,
                            addresses: BccAddress,
                            values: valuesBcc,
                            create: create);

                        if (!to.IsNullOrEmpty())
                        {
                            new OutgoingMailModel()
                            {
                                Title = new Title(Prefix + title),
                                Body = body,
                                From = mailFrom,
                                To = to,
                                Cc = cc,
                                Bcc = bcc
                            }.Send(context: context, ss: ss);
                        }
                    }
                    break;
                case Types.Slack:
                    if (Parameters.Notification.Slack)
                    {
                        new Slack(
                            _context: context,
                            _text: $"*{Prefix}{title}*\n{body}",
                            _username: from)
                                .Send(Address);
                    }
                    break;
                case Types.ChatWork:
                    if (Parameters.Notification.ChatWork)
                    {
                        new ChatWork(
                            _context: context,
                            _text: $"*{Prefix}{title}*\n{body}",
                            _username: from,
                            _token: Token)
                                .Send(Address);
                    }
                    break;
                case Types.Line:
                case Types.LineGroup:
                    if (Parameters.Notification.Line)
                    {
                        new Line(
                            _context: context,
                            _text: $"*{Prefix}{title}*\n{body}",
                            _username: from,
                            _token: Token)
                                .Send(Address, Type == Types.LineGroup);
                    }
                    break;
                case Types.LineWorks:
                    if (Parameters.Notification.LineWorks)
                    {
                        new LineWorks(
                            _context: context,
                            _title: $"{Prefix}{title}",
                            _text: $"{body}")
                                .Send(Address);
                    }
                    break;
                case Types.Teams:
                    if (Parameters.Notification.Teams)
                    {
                        new Teams(
                            _context: context,
                            _text: $"*{Prefix}{title}*\n{body}")
                                .Send(Address);
                    }
                    break;
                case Types.RocketChat:
                    if (Parameters.Notification.RocketChat)
                    {
                        new RocketChat(
                            _context: context,
                            _text: $"*{Prefix}{title}*\n{body}",
                            _username: from)
                                .Send(Address);
                    }
                    break;
                case Types.InCircle:
                    if (Parameters.Notification.InCircle)
                    {
                        new InCircle(
                            _context: context,
                            _text: $"*{Prefix}{title}*\n{body}",
                            _username: from,
                            _token: Token)
                                .Send(Address);
                    }
                    break;
                case Types.HttpClient:
                    if (Parameters.Notification.HttpClient)
                    {
                        new HttpClient(
                            _context: context,
                            _text: body)
                        {
                            MethodType = MethodType,
                            Encoding = Encoding,
                            MediaType = MediaType,
                            Headers = Headers
                        }
                        .Send(Address);
                    }
                    break;
                default:
                    break;
            }
        }

        public void SendByProcess(
            Context context,
            SiteSettings ss,
            string title,
            string body,
            Dictionary<Column, string> valuesTo = null,
            Dictionary<Column, string> valuesCc = null,
            Dictionary<Column, string> valuesBcc = null)
        {
            if (Disabled == true)
            {
                return;
            }
            switch (ss.ProcessNotificationMode)
            {
                case null:
                case SiteSettings.ProcessNotificationModes.Production:
                    Send(
                        context: context,
                        ss: ss,
                        title: title,
                        body: body,
                        valuesTo: valuesTo,
                        valuesCc: valuesCc,
                        valuesBcc: valuesBcc);
                    break;
                case SiteSettings.ProcessNotificationModes.Disabled:
                    WriteProcessNotificationLog(
                        context: context,
                        ss: ss,
                        method: nameof(SendByProcess),
                        message: "Process notification was not sent"
                            + " (ProcessNotificationMode: Disabled).");
                    break;
                case SiteSettings.ProcessNotificationModes.Alternative:
                    SendAlternative(
                        context: context,
                        ss: ss,
                        title: title,
                        body: body,
                        valuesTo: valuesTo,
                        valuesCc: valuesCc,
                        valuesBcc: valuesBcc);
                    break;
                default:
                    WriteProcessNotificationLog(
                        context: context,
                        ss: ss,
                        method: nameof(SendByProcess),
                        message: "Process notification was not sent."
                            + $" ProcessNotificationMode is invalid: {ss.ProcessNotificationMode}.",
                        sysLogType: SysLogModel.SysLogTypes.Warning);
                    break;
            }
        }

        private void SendAlternative(
            Context context,
            SiteSettings ss,
            string title,
            string body,
            Dictionary<Column, string> valuesTo,
            Dictionary<Column, string> valuesCc,
            Dictionary<Column, string> valuesBcc)
        {
            var type = NotificationUtilities.ProcessNotificationAlternativeType(
                context: context,
                ss: ss);
            if (!NotificationUtilities.ProcessNotificationTypes(context: context)
                    .ContainsKey(type.ToInt().ToString())
                || ss.ProcessNotificationAlternativeAddress.IsNullOrEmpty())
            {
                WriteProcessNotificationLog(
                    context: context,
                    ss: ss,
                    method: nameof(SendAlternative),
                    message: "Process notification was not sent."
                        + " Alternative notification settings are invalid."
                        + $" AlternativeType: {type}",
                    sysLogType: SysLogModel.SysLogTypes.Warning);
                return;
            }
            if (!NotificationUtilities.Types(context: context)
                .ContainsKey(Type.ToInt().ToString()))
            {
                WriteProcessNotificationLog(
                    context: context,
                    ss: ss,
                    method: nameof(SendAlternative),
                    message: "Process notification was not sent"
                        + " (ProcessNotificationMode: Alternative)."
                        + " The original notification type is disabled.");
                return;
            }
            var typeText = Displays.Get(
                context: context,
                id: Type.ToString());
            var original = new StringBuilder()
                .AppendLine()
                .AppendLine()
                .AppendLine($"----- {Displays.ProcessNotificationOriginal(context: context)} -----")
                .AppendLine($"{Displays.NotificationType(context: context)}: {typeText}");
            if (Type == Types.Mail)
            {
                original
                    .AppendLine("To: " + MailAddresses(
                        context: context,
                        addresses: Address,
                        values: valuesTo,
                        create: false))
                    .AppendLine("Cc: " + MailAddresses(
                        context: context,
                        addresses: CcAddress,
                        values: valuesCc,
                        create: false))
                    .AppendLine("Bcc: " + MailAddresses(
                        context: context,
                        addresses: BccAddress,
                        values: valuesBcc,
                        create: false));
            }
            new Notification
            {
                Type = type,
                Prefix = $"[{Displays.ProcessNotificationModeAlternative(context: context)}] "
                    + ss.ProcessNotificationAlternativePrefix
                    + Prefix,
                Address = ss.ProcessNotificationAlternativeAddress,
                Token = ss.ProcessNotificationAlternativeToken
            }.Send(
                context: context,
                ss: ss,
                title: title,
                body: body + original.ToString());
        }

        private void WriteProcessNotificationLog(
            Context context,
            SiteSettings ss,
            string method,
            string message,
            SysLogModel.SysLogTypes sysLogType = SysLogModel.SysLogTypes.Info)
        {
            new SysLogModel(
                context: context,
                method: method,
                message: $"{message} SiteId: {ss.SiteId}, NotificationId: {Id}, Type: {Type}",
                sysLogType: sysLogType);
        }

        private string MailAddresses(
            Context context,
            string addresses,
            Dictionary<Column, string> values,
            bool create)
        {
            values?.ForEach(data => addresses = addresses.Replace(
                $"[{data.Key.ColumnName}]",
                ReplacedAddress(
                    context: context,
                    column: data.Key,
                    value: data.Value,
                    create: create)));
            return Addresses.Get(
                context: context,
                addresses: addresses).Join(",");
        }

        private string ReplacedAddress(
            Context context,
            Column column,
            string value,
            bool create)
        {
            if (column.NotAllowedByContract)
            {
                return string.Empty;
            }
            switch (column.ColumnName)
            {
                case "Creator":
                    if (create)
                    {
                        value = context.UserId.ToString();
                    }
                    break;
                case "Updator":
                    value = context.UserId.ToString();
                    break;
            }
            return Addresses.ReplacedAddress(
                context: context,
                column: column,
                value: value);
        }

        public IEnumerable<Column> ColumnCollection(Context context, SiteSettings ss, bool update)
        {
            return (update
                ? MonitorChangesColumns
                : ss.GetEditorColumnNames())?
                    .Select(columnName => ss.GetColumn(
                        context: context,
                        columnName: columnName))
                    .Where(o => o != null)
                    .Where(o => !o.NotAllowedByContract)
                    .ToList();
        }

        public bool HasRelatedUsers()
        {
            return Type == Types.Mail
                && (Address?.Contains(RelatedUsersPlaceholder) == true
                    || CcAddress?.Contains(RelatedUsersPlaceholder) == true
                    || BccAddress?.Contains(RelatedUsersPlaceholder) == true);
        }

        public void ReplaceRelatedUsers(Context context, List<int> users)
        {
            if (!HasRelatedUsers())
            {
                return;
            }
            var addresses = Repository.ExecuteTable(
                context: context,
                statements: Rds.SelectMailAddresses(
                    column: Rds.MailAddressesColumn()
                        .OwnerId()
                        .MailAddress(),
                    where: Rds.MailAddressesWhere()
                        .OwnerId_In(users
                            .Distinct()
                            .Where(userId => SiteInfo.User(
                                context: context,
                                userId: userId).Id != SiteInfo.AnonymousId)
                            .Select(userId => userId.ToLong()))
                        .OwnerType("Users")))
                            .AsEnumerable()
                            .GroupBy(o => o["OwnerId"])
                            .Select(o => MailAddressUtilities.Get(
                                SiteInfo.UserName(
                                    context: context,
                                    userId: o.First().Int("OwnerId")),
                                o.First()["MailAddress"].ToString()))
                            .Join(";");
            Address = Address?.Replace(
                RelatedUsersPlaceholder,
                addresses);
            CcAddress = CcAddress?.Replace(
                RelatedUsersPlaceholder,
                addresses);
            BccAddress = BccAddress?.Replace(
                RelatedUsersPlaceholder,
                addresses);
        }

        public Notification GetRecordingData(Context context, SiteSettings ss)
        {
            var notification = new Notification
            {
                Id = Id,
                Type = Type
            };
            if (!Prefix.IsNullOrEmpty())
            {
                notification.Prefix = Prefix;
            }
            if (!Subject.IsNullOrEmpty())
            {
                notification.Subject = Subject;
            }
            if (AfterCreate == false)
            {
                notification.AfterCreate = AfterCreate;
            }
            if (AfterUpdate == false)
            {
                notification.AfterUpdate = AfterUpdate;
            }
            if (AfterDelete == false)
            {
                notification.AfterDelete = AfterDelete;
            }
            if (AfterCopy == false)
            {
                notification.AfterCopy = AfterCopy;
            }
            if (AfterBulkUpdate == false)
            {
                notification.AfterBulkUpdate = AfterBulkUpdate;
            }
            if (AfterBulkDelete == false)
            {
                notification.AfterBulkDelete = AfterBulkDelete;
            }
            if (AfterImport == false)
            {
                notification.AfterImport = AfterImport;
            }
            if (Disabled == true)
            {
                notification.Disabled = Disabled;
            }
            if (!Address.IsNullOrEmpty())
            {
                notification.Address = Address;
            }
            if (!CcAddress.IsNullOrEmpty())
            {
                notification.CcAddress = CcAddress;
            }
            if (!BccAddress.IsNullOrEmpty())
            {
                notification.BccAddress = BccAddress;
            }
            if (MethodType != MethodTypes.Get)
            {
                notification.MethodType = MethodType;
            }
            if (!MediaType.IsNullOrEmpty())
            {
                notification.MediaType = MediaType;
            }
            if (!Encoding.IsNullOrEmpty())
            {
                notification.Encoding = Encoding;
            }
            if (!Headers.IsNullOrEmpty())
            {
                notification.Headers = Headers;
            }
            if (!Token.IsNullOrEmpty())
            {
                notification.Token = Token;
            }
            if (UseCustomFormat == true)
            {
                notification.UseCustomFormat = UseCustomFormat;
                if (GetDefaultFormat(
                    context: context,
                    ss: ss) != Format)
                {
                    notification.Format = Format;
                }
            }
            if (!Body.IsNullOrEmpty())
            {
                notification.Body = Body;
            }
            if (MonitorChangesColumns?.Any() == true)
            {
                notification.MonitorChangesColumns = MonitorChangesColumns;
            }
            notification.BeforeCondition = BeforeCondition;
            notification.AfterCondition = AfterCondition;
            notification.Expression = Expression;
            return notification;
        }

        public string GetFormat(Context context, SiteSettings ss)
        {
            return Strings.CoalesceEmpty(Format, GetDefaultFormat(
                context: context,
                ss: ss));
        }

        public string GetNoticeFormat(Context context, SiteSettings ss)
        {
            return GetFormat(
                context: context,
                ss: ss)
                    .Split('\n')
                    .Where(line => ss
                        .IncludedColumns(value: line
                            .Trim()
                            .Deserialize<NotificationColumnFormat>()
                            ?.Name)
                        ?.FirstOrDefault()
                        ?.NotAllowedByContract != true)
                    .Join("\n");
        }

        public string GetDefaultFormat(Context context, SiteSettings ss)
        {
            return "{Url}\n"
                + ColumnCollection(
                    context: context,
                    ss: ss,
                    update: true)
                        .Select(o => new NotificationColumnFormat(
                            columnName: o.ColumnName).ToJson())
                        .Join("\n")
                + "\n\n{UserName}<{MailAddress}>";
        }
    }
}