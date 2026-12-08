$(function () {
    $(document).on('change', '#UseGridDesign', function () {
        $('#GridDesignField').toggle($(this).prop('checked'));
    });
    $(document).on('change', '#NoDuplication', function () {
        var visibility = $(this).prop('checked');
        $('#MessageWhenDuplicatedField').toggle(visibility);
    });
    $(document).on('change', '#Anchor', function () {
        var visibility = $(this).prop('checked');
        $('#OpenAnchorNewTabField').toggle(visibility);
        $('#AnchorFormatField').toggle(visibility);
    });
    $(document).on('change', '#AutoPostBack', function () {
        var visibility = $(this).prop('checked');
        $('#ColumnsReturnedWhenAutomaticPostbackField').toggle(visibility);
    });
    $(document).on('change', '#ControlType', function () {
        var visibility = $(this).val() === 'Spinner';
        $('#StepField').toggle(visibility);
    });
    $(document).on('change', '#BinaryStorageProvider', function () {
        var visibilityL = $(this).val() !== 'LocalFolder';
        $('#LimitSizeField').toggle(visibilityL);
        $('#LimitTotalSizeField').toggle(visibilityL);
        var visibilityD = $(this).val() !== 'DataBase';
        $('#LocalFolderLimitSizeField').toggle(visibilityD);
        var visibilityA = $(this).val() === 'LocalFolder';
        $('#LocalFolderLimitTotalSizeField').toggle(visibilityA);
    });
    $(document).on('change', '#EditorFormat', function () {
        var visibility = $(this).val() === 'Ymdhm';
        $('#DateTimeStepField').toggle(visibility);
    });
    $(document).on('change', '#FormatSelector', function () {
        var $control = $(this);
        switch ($control.val()) {
            case '\t':
                $('#FormatField').toggle(true);
                $('#Format').val('');
                break;
            default:
                $('#FormatField').toggle(false);
                $('#Format').val($control.val());
                break;
        }
        $p.setData($('#Format'));
    });
    $(document).on('change', '#NotificationType', function () {
        //Tokenの表示、非表示
        $('#NotificationTokenField').toggle(
            $('#NotificationTokenEnableList')
                .val()
                .split(',')
                .indexOf($('#NotificationType').val()) !== -1
        );
        let type = $(this).val();
        //type:1 Mailのみ表示
        $('#NotificationCcAddressField').toggle(type === '1');
        $('#NotificationBccAddressField').toggle(type === '1');
        //type:9 HttpClientのみ表示
        $('#NotificationMethodTypeField').toggle(type === '9');
        $('#NotificationEncodingField').toggle(type === '9');
        $('#NotificationMediaTypeField').toggle(type === '9');
        $('#NotificationRequestHeadersField').toggle(type === '9');
    });
    $(document).on('change', '#ProcessDataChangeType', function () {
        $('#ProcessDataChangeValueField').toggle(false);
        $('#ProcessDataChangeBaseDateTimeField').toggle(false);
        $('#ProcessDataChangeValueDateTimeField').toggle(false);
        $('#ProcessDataChangeValueColumnNamePeriodField').toggle(false);
        $('#ProcessDataChangeValueColumnNameField').toggle(false);
        $('#ProcessDataChangeValueFormulaField').toggle(false);
        $('#ProcessDataChangeValueFormulaNotUseDisplayNameField').toggle(false);
        $('#ProcessDataChangeValueFormulaIsDisplayErrorField').toggle(false);
        switch ($(this).val()) {
            case 'CopyValue':
            case 'CopyDisplayValue':
                $('#ProcessDataChangeValueColumnNameField').toggle(true);
                break;
            case 'InputValue':
                $('#ProcessDataChangeValueField').toggle(true);
                break;
            case 'InputValueFormula':
                $('#ProcessDataChangeValueFormulaField').toggle(true);
                $('#ProcessDataChangeValueFormulaNotUseDisplayNameField').toggle(true);
                $('#ProcessDataChangeValueFormulaIsDisplayErrorField').toggle(true);
                break;
            case 'InputDate':
                $('#ProcessDataChangeBaseDateTimeField').toggle(true);
                $('#ProcessDataChangeValueDateTimeField').toggle(true);
                $('#ProcessDataChangeValueColumnNamePeriodField').toggle(true);
                $('#ProcessDataChangeBaseDateTime').val('CurrentDate');
                break;
            case 'InputDateTime':
                $('#ProcessDataChangeBaseDateTimeField').toggle(true);
                $('#ProcessDataChangeValueDateTimeField').toggle(true);
                $('#ProcessDataChangeValueColumnNamePeriodField').toggle(true);
                $('#ProcessDataChangeBaseDateTime').val('CurrentTime');
                break;
            default:
                break;
        }
    });
    $(document).on('change', '#ProcessNotificationType', function () {
        $('#ProcessNotificationTokenField').toggle(
            $('#ProcessNotificationTokenEnableList')
                .val()
                .split(',')
                .indexOf($('#ProcessNotificationType').val()) !== -1
        );
        let type = $('#ProcessNotificationType').val();
        //type:1 Mailのみ表示
        $('#ProcessNotificationCcAddressField').toggle(type === '1');
        $('#ProcessNotificationBccAddressField').toggle(type === '1');
    });
    $(document).on('change', '#ProcessNotificationMode', function () {
        //value:2 代替通知のみ代替通知の送信先を表示
        $('#ProcessNotificationAlternativeField').toggle($(this).val() === '2');
    });
    $(document).on('change', '#ProcessNotificationAlternativeType', function () {
        $('#ProcessNotificationAlternativeTokenField').toggle(
            $('#ProcessNotificationAlternativeTokenEnableList')
                .val()
                .split(',')
                .indexOf($(this).val()) !== -1
        );
    });
    $(document).on('change', '#ReminderType', function () {
        var reminderFromVisible =
            $('#ReminderFromEnableList').val().split(',').indexOf($('#ReminderType').val()) !== -1;
        $('#ReminderFromField').toggle(reminderFromVisible);
        $('#ReminderFrom').attr('data-validate-required', reminderFromVisible ? '1' : '0');
        $('#ReminderTokenField').toggle(
            $('#ReminderTokenEnableList').val().split(',').indexOf($('#ReminderType').val()) !== -1
        );
    });
    $(document).on('change', '#AiProviderProviderType', function () {
        var requireConnectionSetting =
            $('#AiProviderConnectionSettingRequiredList')
                .val()
                .split(',')
                .indexOf($(this).val()) !== -1;
        $('#AiProviderConnectionSettingField').toggle(requireConnectionSetting);
        $('#AiProviderConnectionSetting').attr(
            'data-validate-required',
            requireConnectionSetting ? '1' : '0'
        );
        var initialListValue = $('#AiProviderConnectionSettingInitialList').val();
        if (!initialListValue) return;
        var initialList = JSON.parse(initialListValue);
        if (!initialList) return;
        var initialValue = initialList[$(this).val()];
        var $codeEditor = $('#AiProviderConnectionSetting').closest('code-editor');
        if ($codeEditor.length > 0) {
            $codeEditor[0].setValue(initialValue);
        } else {
            $('#AiProviderConnectionSetting').val(initialValue);
            $p.set($('#AiProviderConnectionSetting'), initialValue);
        }
    });
    $(document).on('change', '#NotificationUseCustomFormat', function () {
        $('#NotificationFormatField').toggle($('#NotificationUseCustomFormat').prop('checked'));
    });
    $(document).on('click', '#SummarySettings .grid-row button', function () {
        var $control = $($(this).attr('data-selector'));
        $p.getData($control)[$control.attr('id') + 'Id'] = $(this).attr('data-id');
        $p.send($control);
    });
    $(document).on('change', '#SummaryDestinationCondition', function () {
        $('#SummarySetZeroWhenOutOfConditionField').toggle($(this).val() !== '');
    });
    $(document).on('change', '#FormulaCondition', function () {
        $('#FormulaOutOfConditionField').toggle($(this).val() !== '');
    });
    $(document).on('click', '.add-view-sorter', function () {
        var $control = $(this);
        var prefix = $control.data('prefix');
        var $dataViewSorter = $('#' + prefix + 'ViewSorterSelector option:selected');
        var orderType = $('#' + prefix + 'ViewSorterOrderTypes option:selected').val();
        var orderText = '';
        switch (orderType) {
            case 'asc':
                orderText = '(' + $p.display('OrderAsc') + ')';
                break;
            case 'desc':
                orderText = '(' + $p.display('OrderDesc') + ')';
                break;
        }
        $p.addBasket(
            $('#' + prefix + 'ViewSorters'),
            $dataViewSorter.text() + orderText,
            $dataViewSorter.val() + '&' + orderType
        );
    });
    $(document).on('change', '#StyleAll', function () {
        if ($('#StyleAll').prop('checked')) {
            $('.output-destination-style').addClass('hidden').find('input').prop('checked', false);
        } else {
            $('.output-destination-style').removeClass('hidden').find('input');
        }
    });
    $(document).on('change', '#ScriptAll', function () {
        if ($('#ScriptAll').prop('checked')) {
            $('.output-destination-script').addClass('hidden').find('input').prop('checked', false);
        } else {
            $('.output-destination-script').removeClass('hidden').find('input');
        }
    });
    $(document).on('change', '#HtmlAll', function () {
        if ($('#HtmlAll').prop('checked')) {
            $('.output-destination-html').addClass('hidden').find('input').prop('checked', false);
        } else {
            $('.output-destination-html').removeClass('hidden').find('input');
        }
    });
    $(document).on('change', '#DateFilterSetMode', function () {
        if ($('#DateFilterSetMode').val() === '1') {
            $('#FilterColumnSettingField').removeClass('hidden');
        } else {
            $('#FilterColumnSettingField').addClass('hidden');
        }
    });
    $(document).on('change', '#UseRelatingColumnsOnFilter', function () {
        if ($('#UseRelatingColumnsOnFilter').prop('checked')) {
            $p.set($('#UseGridHeaderFilters'), false);
            $('#UseGridHeaderFilters').prop('disabled', true);
        } else {
            $('#UseGridHeaderFilters').prop('disabled', false);
        }
    });
    $(document).on('change', '#ViewFilters_KeepFilterState', function () {
        $('#ViewFiltersFilterConditionSettingsEditor').toggle();
    });
    $(document).on('change', '#KeepSorterState', function () {
        $('#ViewFiltersSorterConditionSettingsEditor').toggle();
    });
    $(document).on('change', '#DashboardPartType', function () {
        let $control = $(this);
        let selected = $control.val();
        //selected==0: QuickAccess のみ表示
        $('#DashboardPartQuickAccessSitesField').toggle(selected === '0');
        $('#DashboardPartQuickAccessLayoutField').toggle(selected === '0');
        //selected==1: TimeLine のみ表示
        $('#DashboardPartTimeLineSitesField').toggle(selected === '1');
        $('#DashboardPartTimeLineTitleField').toggle(selected === '1');
        $('#DashboardPartTimeLineBodyField').toggle(selected === '1');
        $('#DashboardPartTimeLineDisplayTypeField').toggle(selected === '1');
        $('#DashboardPartTimeLineItemCountField').toggle(selected === '1');
        //selected==2: Customのみ表示
        $('#DashboardPartContentField').toggle(selected === '2');
        //selected==3: CustomHtmlのみ表示
        $('#DashboardPartHtmlContentField').toggle(selected === '3');
        //selected==4: Calendarのみ表示
        $('#DashboardPartCalendarSitesField').toggle(selected === '4');
        $('#DashboardPartCalendarTypeField').toggle(selected === '4');
        $('#DashboardPartCalendarGroupByField').toggle(
            selected === '4' && $('#DashboardPartCalendarType').val() === '1'
        );
        $('#DashboardPartCalendarTimePeriodField').toggle(
            selected === '4' && $('#DashboardPartCalendarType').val() === '1'
        );
        $('#DashboardPartCalendarFromToField').toggle(selected === '4');
        $('#DashboardPartCalendarShowStatusField').toggle(selected === '4');
        //selected==5: Kambanのみ表示
        $('#DashboardPartKambanSitesField').toggle(selected === '5');
        $('#DashboardPartKambanGroupByXField').toggle(selected === '5');
        $('#DashboardPartKambanGroupByYField').toggle(selected === '5');
        $('#DashboardPartKambanAggregateTypeField').toggle(selected === '5');
        $('#DashboardPartKambanValueField').toggle(selected === '5');
        $('#DashboardPartKambanColumnsField').toggle(selected === '5');
        $('#DashboardPartKambanAggregationViewField').toggle(selected === '5');
        $('#DashboardPartKambanShowStatusField').toggle(selected === '5');
        //selected==6: Indexのみ表示
        $('#DashboardPartIndexSitesField').toggle(selected === '6');
        $('#DashboardPartViewIndexTabControl').toggle(selected === '6');
        //selected==1||selected==4|| select==5 ||selected==6: TimeLineとCalendarとKambanとIndexのみ表示
        $('#DashboardPartViewFiltersTabControl').toggle(
            selected === '1' || selected === '4' || selected === '5' || selected === '6'
        );
        //selected==1||selected==6: TimeLineとIndexのみ表示
        $('#DashboardPartViewSortersTabControl').toggle(selected === '1' || selected === '6');
    });
    $(document).on('change', '#DashboardPartCalendarType', function () {
        $('#DashboardPartCalendarGroupByField').toggle(
            $('#DashboardPartCalendarType').val() === '1'
        );
        $('#DashboardPartCalendarTimePeriodField').toggle(
            $('#DashboardPartCalendarType').val() === '1'
        );
    });
    $(document).on('change', '#DashboardPartKambanAggregateType', function () {
        $('#DashboardPartKambanValueField').toggle(
            $('#DashboardPartKambanAggregateType').val() !== 'Count'
        );
    });
    $(document).on('change', '#GuideAllowExpand', function () {
        var visibility = $(this).prop('checked');
        $('#GuideExpandField').toggle(visibility);
    });
});
