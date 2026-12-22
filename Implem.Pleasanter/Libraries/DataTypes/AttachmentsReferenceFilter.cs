using Implem.Libraries.DataSources.SqlServer;
using Implem.Libraries.Utilities;
using Implem.Pleasanter.Libraries.DataSources;
using Implem.Pleasanter.Libraries.Requests;
using Implem.Pleasanter.Libraries.Settings;
using Implem.Pleasanter.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
namespace Implem.Pleasanter.Libraries.DataTypes
{
    public static class AttachmentsReferenceFilter
    {
        private const string AttachmentsType = "Attachments";
        private const string TemporaryType = "Temporary";

        private enum Marks
        {
            None,
            Added,
            Deleted,
            Linked
        }

        private class BinaryRow
        {
            public int TenantId;
            public long ReferenceId;
            public string Guid;
            public string BinaryType;
            public int Creator;
            public DateTime CreatedTime;
            public DateTime UpdatedTime;
        }

        public static void RemoveOnUpdate(
            Context context,
            SiteSettings ss,
            Dictionary<string, Attachments> attachmentsHash,
            Dictionary<string, string> savedAttachmentsHash,
            long referenceId)
        {
            Remove(
                context: context,
                ss: ss,
                attachmentsHash: attachmentsHash,
                savedAttachmentsHash: savedAttachmentsHash,
                referenceId: referenceId,
                create: false);
        }

        public static void RemoveOnCreate(
            Context context,
            SiteSettings ss,
            Dictionary<string, Attachments> attachmentsHash)
        {
            Remove(
                context: context,
                ss: ss,
                attachmentsHash: attachmentsHash,
                savedAttachmentsHash: null,
                referenceId: 0,
                create: true);
        }

        private static void Remove(
            Context context,
            SiteSettings ss,
            Dictionary<string, Attachments> attachmentsHash,
            Dictionary<string, string> savedAttachmentsHash,
            long referenceId,
            bool create)
        {
            var marked = attachmentsHash?.Values
                .Where(static attachments => attachments != null)
                .SelectMany(static attachments => attachments)
                .Where(static attachment => attachment != null
                    && MarkOf(attachment: attachment) != Marks.None)
                .ToList();
            if (marked?.Any() != true)
            {
                return;
            }
            var savedHash = SavedHash(savedAttachmentsHash: savedAttachmentsHash);
            var savedGuids = savedHash.Values
                .SelectMany(static attachments => attachments)
                .Select(static attachment => attachment.Guid)
                .ToHashSet();
            var rows = ReadRows(
                context: context,
                guids: marked
                    .Where(attachment => NeedsRows(
                        attachment: attachment,
                        savedGuids: savedGuids,
                        create: create))
                    .Select(static attachment => attachment.Guid));
            var removing = marked
                .Where(attachment => MustRemove(
                    context: context,
                    ss: ss,
                    attachment: attachment,
                    rows: rows,
                    savedGuids: savedGuids,
                    referenceId: referenceId,
                    create: create))
                .ToList();
            if (!removing.Any())
            {
                return;
            }
            attachmentsHash
                .Where(static pair => pair.Value != null)
                .ForEach(pair => RestoreOrRemove(
                    context: context,
                    attachments: pair.Value,
                    saved: savedHash.Get(pair.Key),
                    removing: removing,
                    rows: rows,
                    referenceId: referenceId,
                    allowsDelete: ss.GetColumn(
                        context: context,
                        columnName: pair.Key)?.AllowDeleteAttachments != false));
        }

        private static void RestoreOrRemove(
            Context context,
            Attachments attachments,
            List<Attachment> saved,
            List<Attachment> removing,
            List<BinaryRow> rows,
            long referenceId,
            bool allowsDelete)
        {
            for (var index = attachments.Count - 1; index >= 0; index--)
            {
                var attachment = attachments[index];
                if (!removing.Contains(attachment))
                {
                    continue;
                }
                var savedAttachment = saved?.FirstOrDefault(candidate => string.Equals(
                    candidate.Guid,
                    attachment.Guid,
                    StringComparison.Ordinal));
                string result;
                if (savedAttachment == null)
                {
                    attachments.RemoveAt(index);
                    result = "Removed attachment from the record.";
                }
                else if (MarkOf(attachment: attachment) == Marks.Deleted
                    && allowsDelete
                    && !HasRecordAttachmentRow(
                        context: context,
                        attachment: attachment,
                        rows: rows,
                        referenceId: referenceId,
                        strict: false))
                {
                    attachments.RemoveAt(index);
                    result = "Removed saved attachment without row of the record.";
                }
                else
                {
                    attachments[index] = savedAttachment;
                    result = "Restored saved attachment of the record.";
                }
                new SysLogModel(
                    context: context,
                    method: $"{nameof(AttachmentsReferenceFilter)}.{nameof(Remove)}",
                    message: $"{result} Action='{MarkOf(attachment: attachment)}' Guid='{attachment.Guid}' Name='{attachment.Name ?? attachment.FileName}'",
                    sysLogType: SysLogModel.SysLogTypes.Info);
            }
        }

        public static void KeepStoredFilesOnDelete(
            Context context,
            Dictionary<string, Attachments> attachmentsHash,
            long referenceId)
        {
            var deleting = attachmentsHash?.Values
                .Where(static attachments => attachments != null)
                .SelectMany(static attachments => attachments)
                .Where(static attachment => attachment != null
                    && !attachment.Guid.IsNullOrEmpty()
                    && attachment.Added != true
                    && attachment.Deleted == true
                    && !attachment.Overwritten.HasValue)
                .ToList();
            if (deleting?.Any() != true)
            {
                return;
            }
            var rows = ReadRows(
                context: context,
                guids: deleting.Select(static attachment => attachment.Guid));
            deleting
                .Where(attachment => HasOtherStoredRow(
                    context: context,
                    attachment: attachment,
                    rows: rows,
                    referenceId: referenceId,
                    create: false))
                .ForEach(attachment =>
                {
                    attachment.Overwritten = true;
                    new SysLogModel(
                        context: context,
                        method: $"{nameof(AttachmentsReferenceFilter)}.{nameof(KeepStoredFilesOnDelete)}",
                        message: $"Kept stored file of attachment on deleting the record. Guid='{attachment.Guid}' Name='{attachment.Name ?? attachment.FileName}'",
                        sysLogType: SysLogModel.SysLogTypes.Info);
                });
        }

        private static Marks MarkOf(Attachment attachment)
        {
            if (attachment.Added == true)
            {
                return Marks.Added;
            }
            if (attachment.Deleted == true)
            {
                return Marks.Deleted;
            }
            if (attachment.Action == "Linked")
            {
                return Marks.Linked;
            }
            return Marks.None;
        }

        private static bool NeedsRows(
            Attachment attachment,
            HashSet<string> savedGuids,
            bool create)
        {
            switch (MarkOf(attachment: attachment))
            {
                case Marks.Added:
                case Marks.Linked:
                    return true;
                case Marks.Deleted:
                    return !create
                        && IsSaved(
                            attachment: attachment,
                            savedGuids: savedGuids);
                default:
                    return false;
            }
        }

        private static bool MustRemove(
            Context context,
            SiteSettings ss,
            Attachment attachment,
            List<BinaryRow> rows,
            HashSet<string> savedGuids,
            long referenceId,
            bool create)
        {
            switch (MarkOf(attachment: attachment))
            {
                case Marks.Deleted:
                    return create
                        || !IsSaved(
                            attachment: attachment,
                            savedGuids: savedGuids)
                        || !HasRecordAttachmentRow(
                            context: context,
                            attachment: attachment,
                            rows: rows,
                            referenceId: referenceId)
                        || HasOtherStoredRow(
                            context: context,
                            attachment: attachment,
                            rows: rows,
                            referenceId: referenceId,
                            create: create);
                case Marks.Linked:
                    var referenceIds = Attachment.LinkableReferenceIds(
                        ss: ss,
                        referenceId: referenceId);
                    bool IsLinkable(BinaryRow row) => IsLinkableRow(
                        context: context,
                        attachment: attachment,
                        row: row,
                        referenceIds: referenceIds);
                    var passes = (!create
                            && (IsSaved(
                                    attachment: attachment,
                                    savedGuids: savedGuids)
                                || HasRecordAttachmentRow(
                                    context: context,
                                    attachment: attachment,
                                    rows: rows,
                                    referenceId: referenceId)))
                        || rows.Any(IsLinkable);
                    return !passes
                        || HasOtherStoredRow(
                            context: context,
                            attachment: attachment,
                            rows: rows,
                            referenceId: referenceId,
                            create: create,
                            excluded: IsLinkable);
                case Marks.Added:
                    return HasOtherStoredRow(
                            context: context,
                            attachment: attachment,
                            rows: rows,
                            referenceId: referenceId,
                            create: create)
                        || LacksExactRecordAttachmentRow(
                            context: context,
                            attachment: attachment,
                            rows: rows,
                            referenceId: referenceId)
                        || LacksOwnTemporaryRow(
                            context: context,
                            attachment: attachment,
                            rows: rows);
                default:
                    return false;
            }
        }

        private static bool HasRecordAttachmentRow(
            Context context,
            Attachment attachment,
            List<BinaryRow> rows,
            long referenceId,
            bool strict = true)
        {
            return RowsOf(
                rows: rows,
                guid: attachment.Guid,
                strict: strict)
                    .Any(row => row.TenantId == context.TenantId
                        && row.BinaryType == AttachmentsType
                        && row.ReferenceId == referenceId);
        }

        private static bool IsLinkableRow(
            Context context,
            Attachment attachment,
            BinaryRow row,
            long[] referenceIds)
        {
            return string.Equals(
                    row.Guid,
                    attachment.Guid,
                    StringComparison.Ordinal)
                && row.TenantId == context.TenantId
                && row.BinaryType == AttachmentsType
                && row.Creator == context.UserId
                && row.CreatedTime == row.UpdatedTime
                && referenceIds.Contains(row.ReferenceId);
        }

        private static bool HasOtherStoredRow(
            Context context,
            Attachment attachment,
            List<BinaryRow> rows,
            long referenceId,
            bool create,
            Func<BinaryRow, bool> excluded = null)
        {
            return RowsOf(
                rows: rows,
                guid: attachment.Guid,
                strict: false)
                    .Where(static row => row.BinaryType != TemporaryType)
                    .Where(row => excluded?.Invoke(row) != true)
                    .Any(row => create
                        || row.TenantId != context.TenantId
                        || row.BinaryType != AttachmentsType
                        || row.ReferenceId != referenceId);
        }

        private static bool LacksExactRecordAttachmentRow(
            Context context,
            Attachment attachment,
            List<BinaryRow> rows,
            long referenceId)
        {
            return RowsOf(
                rows: rows,
                guid: attachment.Guid,
                strict: false)
                    .Any(static row => row.BinaryType != TemporaryType)
                && !HasRecordAttachmentRow(
                    context: context,
                    attachment: attachment,
                    rows: rows,
                    referenceId: referenceId);
        }

        private static bool LacksOwnTemporaryRow(
            Context context,
            Attachment attachment,
            List<BinaryRow> rows)
        {
            if (Attachments.UsesLocalTemporaryStorage(api: context.Api))
            {
                return false;
            }
            return !RowsOf(
                rows: rows,
                guid: attachment.Guid,
                strict: true)
                    .Any(row => row.TenantId == context.TenantId
                        && row.BinaryType == TemporaryType
                        && row.Creator == context.UserId);
        }

        private static bool IsSaved(
            Attachment attachment,
            HashSet<string> savedGuids)
        {
            return !attachment.Guid.IsNullOrEmpty()
                && savedGuids.Contains(attachment.Guid);
        }

        private static Dictionary<string, List<Attachment>> SavedHash(Dictionary<string, string> savedAttachmentsHash)
        {
            return savedAttachmentsHash
                ?.Where(static pair => !pair.Value.IsNullOrEmpty())
                .ToDictionary(
                    static pair => pair.Key,
                    static pair => (pair.Value.Deserialize<Attachments>() ?? new Attachments())
                        .Where(static attachment => !(attachment?.Guid).IsNullOrEmpty())
                        .ToList())
                ?? new Dictionary<string, List<Attachment>>();
        }

        private static List<BinaryRow> ReadRows(
            Context context,
            IEnumerable<string> guids)
        {
            var queryGuids = QueryGuids(guids: guids);
            if (!queryGuids.Any())
            {
                return new List<BinaryRow>();
            }
            return Repository.ExecuteTable(
                context: context,
                statements: Rds.SelectBinaries(
                    column: Rds.BinariesColumn()
                        .TenantId()
                        .ReferenceId()
                        .Guid()
                        .BinaryType()
                        .Creator()
                        .CreatedTime()
                        .UpdatedTime(),
                    where: Rds.BinariesWhere()
                        .Guid(
                            value: queryGuids,
                            multiParamOperator: " or ")))
                .AsEnumerable()
                .Select(static dataRow => new BinaryRow
                {
                    TenantId = dataRow.Int("TenantId"),
                    ReferenceId = dataRow.Long("ReferenceId"),
                    Guid = dataRow.String("Guid"),
                    BinaryType = dataRow.String("BinaryType"),
                    Creator = dataRow.Int("Creator"),
                    CreatedTime = dataRow.DateTime("CreatedTime"),
                    UpdatedTime = dataRow.DateTime("UpdatedTime")
                })
                .ToList();
        }

        internal static bool ExistsStoredRow(
            Context context,
            IEnumerable<string> guids)
        {
            var queryGuids = QueryGuids(guids: guids ?? Enumerable.Empty<string>());
            if (!queryGuids.Any())
            {
                return false;
            }
            var existsInTable = Repository.ExecuteScalar_int(
                context: context,
                statements: Rds.SelectCount(
                    tableName: "Binaries",
                    where: Rds.BinariesWhere()
                        .Guid(
                            value: queryGuids,
                            multiParamOperator: " or ")
                        .Or(or: Rds.BinariesWhere()
                            .BinaryType(
                                value: TemporaryType,
                                _operator: "<>")
                            .Add(and: Rds.BinariesWhere()
                                .TenantId(context.TenantId)
                                .BinaryType(TemporaryType)
                                .Creator(
                                    value: context.UserId,
                                    _operator: "<>"))))) > 0;
            if (existsInTable)
            {
                return true;
            }
            return Repository.ExecuteScalar_int(
                context: context,
                statements: Rds.SelectCount(
                    tableName: "Binaries",
                    tableType: Sqls.TableTypes.Deleted,
                    where: Rds.BinariesWhere()
                        .Guid(
                            value: queryGuids,
                            multiParamOperator: " or ")
                        .BinaryType(
                            value: TemporaryType,
                            _operator: "<>"))) > 0;
        }

        private static List<string> QueryGuids(IEnumerable<string> guids)
        {
            return guids
                .Where(static guid => !guid.IsNullOrEmpty())
                .SelectMany(static guid => new[]
                {
                    guid,
                    guid.ToUpperInvariant(),
                    guid.ToLowerInvariant()
                })
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }

        private static IEnumerable<BinaryRow> RowsOf(
            List<BinaryRow> rows,
            string guid,
            bool strict)
        {
            var comparison = strict
                ? StringComparison.Ordinal
                : StringComparison.OrdinalIgnoreCase;
            return rows.Where(row => string.Equals(
                row.Guid,
                guid,
                comparison));
        }
    }
}