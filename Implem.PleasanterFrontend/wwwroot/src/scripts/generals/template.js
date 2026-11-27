$p.templates = function ($control) {
    $p.send($control, 'MainForm');
    if ($p.responsive() && screen.width < 1025) {
        $p.openResponsiveMenu();
    }
};

$p.setTemplate = function () {
    var selector = '.template-selectable .control-selectable';
    var $container = $('#TemplateTabsContainer:not(.applied)');
    $container
        .tabs({
            beforeActivate: function (event, ui) {
                var $list = ui.newPanel.find(selector);
                $p.selectFirstTemplate($list);
                $p.setTemplateData($list);
            }
        })
        .addClass('applied');
    if ($container.length) {
        var $first = $container.find('.ui-tabs-panel:visible ' + selector);
        if ($p.selectFirstTemplate($first)) {
            $p.setTemplateData($first);
        }
    }
    $(selector).selectable({
        selected: function (event, ui) {
            $(ui.selected)
                .addClass('ui-selected')
                .siblings()
                .removeClass('ui-selected')
                .each(function (key, value) {
                    $(value).find('*').removeClass('ui-selected');
                });
        },
        stop: function () {
            $p.setTemplateData($(this));
        }
    });
};

$p.selectFirstTemplate = function ($control) {
    if (!$control.length || $control.find('li.ui-selected').length) return false;
    var $first = $control.find('li').first();
    if (!$first.length) return false;
    $first.addClass('ui-selected');
    return true;
};

$(document).on('dblclick', '.template-selectable .control-selectable li', function () {
    var $control = $(this).closest('.control-selectable');
    if (!$(this).hasClass('ui-selected')) {
        $(this).addClass('ui-selected').siblings().removeClass('ui-selected');
        $p.setTemplateData($control);
    }
    var $button = $('#OpenSiteTitleDialog');
    if ($button.length && $button.is(':visible')) {
        $p.openSiteTitleDialog($button);
    }
});

$p.setTemplateData = function ($control) {
    var selected = $control.find('li.ui-selected');
    var show = selected.length === 1;
    $p.setData($control);
    $p.send($control);
    $('#OpenSiteTitleDialog').removeClass('hidden').toggle(show);
    $('#SiteTitle').val(show ? selected[0].innerText : '');
    $('#TemplateId').val(show ? selected[0].getAttribute('data-value') : '');
    $('#Template_Title').val(show ? selected[0].innerText : '');
    $('#Template_Id').val(show ? selected[0].getAttribute('data-value') : '');
};

$p.setTemplateViewer = function () {
    $('.template-tab-container').tabs().addClass('applied');
};

$p.openSiteTitleDialog = function ($control) {
    if ($('#FieldSetUserTemplate').attr('aria-hidden') === 'false') {
        $('#CreateUserTemplate_Title').text($('#SiteTitle').val());
        $('#CreateUserTemplateDialog').dialog({
            modal: true,
            width: '370px',
            appendTo: '#Application',
            resizable: false
        });
    } else {
        $('#SiteTitleDialog').dialog({
            modal: true,
            width: '370px',
            appendTo: '#Application',
            resizable: false,
            open: function () {
                $('#SiteTitle').trigger('focus').trigger('select');
            }
        });
    }
};

$p.refreshTemplateSelector = function () {
    $('#TemplateTabsContainer').tabs('refresh');
    if ($('#FieldSetUserTemplate').attr('aria-hidden') === 'false') {
        $p.setTemplateData($('#UserTemplateTemplates'));
    }
};

$p.openImportUserTemplateDialog = function ($control) {
    $('#ImportUserTemplateForm').validate().resetForm();
    $p.set($('#ImportUserTemplate_Import'), '');
    $p.set($('#ImportUserTemplate_Title'), '');
    $p.set($('#ImportUserTemplate_Description'), '');
    $p.set($('#ImportUserTemplate_SearchText'), $('#Template_SearchText').val());
    $('#ImportUserTemplateDialog').dialog({
        modal: true,
        width: '520px'
    });
    if ($p.responsive() && screen.width < 1025) {
        $p.openResponsiveMenu();
    }
};

$p.importUserTemplate = function ($control) {
    $p.store.$form = $('#ImportUserTemplateForm');
    if ($control.hasClass('validate')) {
        $p.formValidate($p.store.$form, $control);
        if (!$p.store.$form.valid()) {
            $p.setValidationError($p.store.$form);
            $p.setErrorMessage('ValidationError');
            if (!$control.closest('.ui-dialog')) {
                $('html,body').animate({
                    scrollTop: $('.error:first').offset().top
                });
            }
            return false;
        }
    }
    var data = new FormData();
    data.append('file', $('#ImportUserTemplate_Import').prop('files')[0]);
    data.append('Title', $('#ImportUserTemplate_Title').val());
    data.append('Description', $('#ImportUserTemplate_Description').val());
    data.append('SearchText', $('#Template_SearchText').val());
    $p.multiUpload(
        $('.main-form').attr('action').replace('_action_', $control.attr('data-action')),
        data,
        $control
    );
    return true;
};

$p.openEditUserTemplateDialog = function () {
    $('#EditUserTemplateDialog').dialog({
        modal: true,
        width: '520px'
    });
    if ($p.responsive() && screen.width < 1025) {
        $p.openResponsiveMenu();
    }
};
